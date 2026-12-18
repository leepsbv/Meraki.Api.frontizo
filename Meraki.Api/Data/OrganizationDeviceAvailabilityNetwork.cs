namespace Meraki.Api.Data;

/// <summary>Network assignment in a device availability response.</summary>
[DataContract]
public class OrganizationDeviceAvailabilityNetwork
{
	/// <summary>Network identifier.</summary>
	[ApiAccess(ApiAccess.Read)]
	[DataMember(Name = "id")]
	public string Id { get; set; } = string.Empty;
}
