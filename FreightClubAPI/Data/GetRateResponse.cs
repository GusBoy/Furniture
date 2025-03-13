using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FreightClubApi.Data
{

    public class GetRateResponse
    {
        public bool? AllPickupLocationHaveCoverage { get; set; }
        public string Quote { get; set; }
        public Totalnetcharge TotalNetCharge { get; set; }
        public string OrderReferenceId { get; set; }
        public int? ShipmentNumber { get; set; }
        public string[] Warnings { get; set; }
        public string PickupDate { get; set; }
        public Suggestedfreightclasses SuggestedFreightClasses { get; set; }
        public Compositeratequote[] CompositeRateQuote { get; set; }


        [JsonIgnore]
        public string Error { get;set; }
    }

    public class Totalnetcharge
    {
        public float? Value { get; set; }
        public string Unit { get; set; }
    }

    public class Suggestedfreightclasses
    {
    }

    public class Compositeratequote
    {
        public Quote[] Quotes { get; set; }
    }

    public class Quote
    {
        public int? QuoteNumber { get; set; }
        public float? NetCharge { get; set; }
        public string QuoteType { get; set; }
        public string ServiceLevel { get; set; }
        public float? Weight { get; set; }
        public string ServiceLevelDescription { get; set; }
        public string ShipMethodCode { get; set; }
        public string CarrierName { get; set; }
        public string CarrierLogo { get; set; }
        public string CarrierScacCode { get; set; }
        public string CarrierDescription { get; set; }
        public string ShipMethodName { get; set; }
        public string ShipMethodShortDesc { get; set; }
        public string ShipMethodDescription { get; set; }
        public string TransitTime { get; set; }
        public float? TransitDays { get; set; }
        public int? TransitSource { get; set; }
        public string PickUpTime { get; set; }
        public int? ProfileCarrierAccountId { get; set; }
        public string TransitTimeInfo { get; set; }
        public string PickUpTimeInfo { get; set; }
        public int? CarrierId { get; set; }
        public int? BrokerId { get; set; }
        public string BrokerSCAC { get; set; }
        public string FinalMileCarrierScacCode { get; set; }
        public string ClientContractServiceOptionType { get; set; }
        public string InsuranceInfo { get; set; }
        public string CarrierWarning { get; set; }
        public int? TransitTimeSort { get; set; }
        public string ServiceGroup { get; set; }
        public Extraservice[] ExtraServices { get; set; }
        public Warning[] Warnings { get; set; }
        public DateTime MinPickupDate { get; set; }
        public DateTime MaxPickupDate { get; set; }
        public bool? IsParcel { get; set; }
        public int? OverageProgram { get; set; }
    }

    public class Extraservice
    {
        public int? AccessorialId { get; set; }
        public int? OrderLineId { get; set; }
        public float? Price { get; set; }
        public string AddOnDescription { get; set; }
        public float? DeductibleCost { get; set; }
        public string CoverageDetails { get; set; }
        public string ServiceIcon { get; set; }
    }

    public class Warning
    {
        public int? ID { get; set; }
        public string Description { get; set; }
    }

}
