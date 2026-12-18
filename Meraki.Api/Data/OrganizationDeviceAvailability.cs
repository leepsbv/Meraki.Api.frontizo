namespace Meraki.Api.Data;

/// <summary>The last reported availability of an organization device.</summary>
[DataContract]
public class OrganizationDeviceAvailability : NamedItem
{
	/// <summary>Device serial number.</summary>
	[ApiAccess(ApiAccess.Read)]
	[DataMember(Name = "serial")]
	public string Serial { get; set; } = string.Empty;

	/// <summary>Device MAC address.</summary>
	[ApiAccess(ApiAccess.Read)]
	[DataMember(Name = "mac")]
	public string Mac { get; set; } = string.Empty;

	/// <summary>Meraki product family.</summary>
	[ApiAccess(ApiAccess.Read)]
	[DataMember(Name = "productType")]
	public string ProductType { get; set; } = string.Empty;

	/// <summary>Availability as reported by Meraki, including any new status values.</summary>
	[ApiAccess(ApiAccess.Read)]
	[DataMember(Name = "status")]
	public string Status { get; set; } = string.Empty;

	/// <summary>Tags assigned to the device.</summary>
	[ApiAccess(ApiAccess.Read)]
	[DataMember(Name = "tags")]
	public List<string> Tags { get; set; } = [];

	/// <summary>Network assignment, if reported.</summary>
	[ApiAccess(ApiAccess.Read)]
	[DataMember(Name = "network")]
	public OrganizationDeviceAvailabilityNetwork? Network { get; set; }
}
