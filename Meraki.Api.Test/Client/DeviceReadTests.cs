using System.Net;
using System.Text;
using Meraki.Api.Sections.General.Organizations;
using Meraki.Api.Interfaces.General.Organizations;
using Microsoft.Extensions.Logging.Abstractions;

namespace Meraki.Api.Test.Client;

[CLSCompliant(false)]
public class DeviceReadTests
{
	private sealed class Handler(params HttpStatusCode[] codes) : HttpMessageHandler
	{
		public List<string> Requests { get; } = [];

		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			cancellationToken.ThrowIfCancellationRequested();
			Assert.Equal(HttpMethod.Get, request.Method);
			Requests.Add(Uri.UnescapeDataString(request.RequestUri!.PathAndQuery));
			int index = Requests.Count - 1;
			string body = codes.Length == 0 ? "[]" :
				$$"""[{"serial":"s{{index}}","networkId":"n","network":{"id":"n"},"status":"future","tags":null,"productType":"campusGateway"}]""";
			var response = new HttpResponseMessage(codes.Length == 0 ? HttpStatusCode.OK : codes[index])
			{
				RequestMessage = request,
				Content = new StringContent(body, Encoding.UTF8, "application/json")
			};
			if (index + 1 < codes.Length)
			{
				response.Headers.Add("Link", "<https://example.invalid/devices?startingAfter=cursor>; rel=next");
			}
			return Task.FromResult(response);
		}
	}

	private static OrganizationsDeviceSection Client(HttpClient http)
	{
		http.BaseAddress = new Uri("https://example.invalid");
		var api = RestService.For<IOrganizationsDevices>(http, new RefitSettings
		{
			ContentSerializer = new CustomNewtonsoftJsonContentSerializer(new MerakiClientOptions(), NullLogger.Instance),
			CollectionFormat = CollectionFormat.Multi
		});
		return new OrganizationsDeviceSection { Devices = api };
	}

	[Fact]
	public async Task Devices_SendNetworkFilterOnSingleAndAllPages()
	{
		using var handler = new Handler(HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK);
		using var http = new HttpClient(handler);
		var client = Client(http);
		await client.GetOrganizationDevicesAsync("org", networksIds: ["n", "another"], cancellationToken: TestContext.Current.CancellationToken);
		Assert.Contains("networkIds[]=another", handler.Requests[0]);
		var devices = await client.GetOrganizationDevicesAllAsync("org", networksIds: ["n"], cancellationToken: TestContext.Current.CancellationToken);
		Assert.Equal(2, devices.Count);
		Assert.All(devices, device => Assert.Equal(ProductType.CampusGateway, device.ProductType));
		Assert.All(handler.Requests, path =>
		{
			Assert.StartsWith("/organizations/org/devices?", path);
			Assert.Contains("networkIds[]=n", path);
			Assert.DoesNotContain("networksIds", path);
		});
		Assert.Contains("startingAfter=cursor", handler.Requests.Last());
	}

	[Fact]
	public async Task Availability_PreservesFiltersAndReadsNestedNetworkOnAllPages()
	{
		using var handler = new Handler(HttpStatusCode.OK, HttpStatusCode.OK);
		using var http = new HttpClient(handler);
		var result = await Client(http).GetOrganizationDevicesAvailabilitiesAllAsync("org",
			networkIds: ["n"], statuses: ["online", "alerting"], productTypes: ["switch"], cancellationToken: TestContext.Current.CancellationToken);
		Assert.Collection(result, first => Assert.Equal("s0", first.Serial), second => Assert.Equal("s1", second.Serial));
		Assert.Equal("n", result[0].Network?.Id);
		Assert.Equal("future", result[0].Status);
		Assert.Empty(result[0].Tags);
		Assert.All(handler.Requests, path =>
		{
			Assert.StartsWith("/organizations/org/devices/availabilities?", path);
			Assert.Contains("networkIds[]=n", path);
			Assert.Contains("statuses[]=online", path);
			Assert.Contains("statuses[]=alerting", path);
			Assert.Contains("productTypes[]=switch", path);
		});
		Assert.Contains("startingAfter=cursor", handler.Requests.Last());
	}

	[Fact]
	public async Task Availability_EmptyPageReturnsEmptyList()
	{
		using var http = new HttpClient(new Handler());
		Assert.Empty(await Client(http).GetOrganizationDevicesAvailabilitiesAsync("org", cancellationToken: TestContext.Current.CancellationToken));
	}

	[Theory]
	[InlineData(401)]
	[InlineData(403)]
	[InlineData(404)]
	[InlineData(429)]
	[InlineData(503)]
	public async Task Availability_FailedSecondPageThrowsInsteadOfReturningPartialResults(int code)
	{
		using var http = new HttpClient(new Handler(HttpStatusCode.OK, (HttpStatusCode)code));
		var client = Client(http);
		var error = await Assert.ThrowsAsync<ApiException>(() => client.GetOrganizationDevicesAvailabilitiesAllAsync("org", cancellationToken: TestContext.Current.CancellationToken));
		Assert.Equal((HttpStatusCode)code, error.StatusCode);
	}

	[Fact]
	public async Task Availability_PropagatesCancellation()
	{
		using var http = new HttpClient(new Handler());
		var client = Client(http);
		await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
			client.GetOrganizationDevicesAvailabilitiesAllAsync("org", cancellationToken: new CancellationToken(true)));
	}
}
