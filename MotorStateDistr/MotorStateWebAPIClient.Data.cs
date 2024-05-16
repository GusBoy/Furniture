#pragma warning disable CS8603 // Possible null reference return.
#pragma warning disable CS8618 
#pragma warning disable CA1507 

namespace MotorStateAPI.Data
{
    using System = global::System;


    public partial class AccountSummary
    {
        [Newtonsoft.Json.JsonProperty("CreditLimit", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? CreditLimit { get; set; }

        [Newtonsoft.Json.JsonProperty("AvailableCredit", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? AvailableCredit { get; set; }

        [Newtonsoft.Json.JsonProperty("OnOrderAmount", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? OnOrderAmount { get; set; }

        [Newtonsoft.Json.JsonProperty("CurrentBalance", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? CurrentBalance { get; set; }

        [Newtonsoft.Json.JsonProperty("LastStatementBalance", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? LastStatementBalance { get; set; }

        [Newtonsoft.Json.JsonProperty("BalanceAged0To30Days", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? BalanceAged0To30Days { get; set; }

        [Newtonsoft.Json.JsonProperty("BalanceAged30To60Days", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? BalanceAged30To60Days { get; set; }

        [Newtonsoft.Json.JsonProperty("BalanceAged60To90Days", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? BalanceAged60To90Days { get; set; }

        [Newtonsoft.Json.JsonProperty("BalanceAged90PlusDays", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? BalanceAged90PlusDays { get; set; }

        [Newtonsoft.Json.JsonProperty("MiscCreditBalance", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? MiscCreditBalance { get; set; }

        [Newtonsoft.Json.JsonProperty("UnappliedCash", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? UnappliedCash { get; set; }

        [Newtonsoft.Json.JsonProperty("LastPurchaseAmount", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? LastPurchaseAmount { get; set; }

        [Newtonsoft.Json.JsonProperty("LastPurchaseDate", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.DateTimeOffset? LastPurchaseDate { get; set; }

        [Newtonsoft.Json.JsonProperty("LastPaymentAmount", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? LastPaymentAmount { get; set; }

        [Newtonsoft.Json.JsonProperty("LastPaymentDate", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.DateTimeOffset? LastPaymentDate { get; set; }

        [Newtonsoft.Json.JsonProperty("SalesYTD", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? SalesYTD { get; set; }

        [Newtonsoft.Json.JsonProperty("ReturnsYTD", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? ReturnsYTD { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static AccountSummary FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<AccountSummary>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

    /// <summary>
    /// This is a manufacturerDto description
    /// </summary>
 
    public partial class Brand
    {
        /// <summary>
        /// The three letter code that Motor State uses to prefix the part numbers that are part of a brand
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Code", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Code { get; set; }

        [Newtonsoft.Json.JsonProperty("Name", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Name { get; set; }

        [Newtonsoft.Json.JsonProperty("Description", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Description { get; set; }

        [Newtonsoft.Json.JsonProperty("Address", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Address { get; set; }

        [Newtonsoft.Json.JsonProperty("City", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string City { get; set; }

        [Newtonsoft.Json.JsonProperty("State", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string State { get; set; }

        [Newtonsoft.Json.JsonProperty("PhoneNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string PhoneNumber { get; set; }

        [Newtonsoft.Json.JsonProperty("Hours", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Hours { get; set; }

        [Newtonsoft.Json.JsonProperty("Webpage", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Webpage { get; set; }

        [Newtonsoft.Json.JsonProperty("Categories", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.Collections.Generic.ICollection<string> Categories { get; set; }

        [Newtonsoft.Json.JsonProperty("Catalogs", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.Collections.Generic.ICollection<string> Catalogs { get; set; }

        [Newtonsoft.Json.JsonProperty("MapDetails", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string MapDetails { get; set; }

        [Newtonsoft.Json.JsonProperty("IsInventoryAvailable", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? IsInventoryAvailable { get; set; }

        [Newtonsoft.Json.JsonProperty("BrandResources", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.Collections.Generic.ICollection<BrandResource> BrandResources { get; set; }

        [Newtonsoft.Json.JsonProperty("IsNew", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string IsNew { get; set; }

        [Newtonsoft.Json.JsonProperty("Offered", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? Offered { get; set; }

        [Newtonsoft.Json.JsonProperty("OfferedDate", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.DateTimeOffset? OfferedDate { get; set; }

        [Newtonsoft.Json.JsonProperty("BusinessFocus", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string BusinessFocus { get; set; }

        [Newtonsoft.Json.JsonProperty("NotShowBrandInMotorStateWeb", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? NotShowBrandInMotorStateWeb { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static Brand FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<Brand>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public partial class BrandResource
    {
        [Newtonsoft.Json.JsonProperty("Id", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.Guid? Id { get; set; }

        [Newtonsoft.Json.JsonProperty("Type", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public int? Type { get; set; }

        [Newtonsoft.Json.JsonProperty("PartNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string PartNumber { get; set; }

        [Newtonsoft.Json.JsonProperty("Description", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Description { get; set; }

        [Newtonsoft.Json.JsonProperty("SearchDescription", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string SearchDescription { get; set; }

        [Newtonsoft.Json.JsonProperty("CreatedBy", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string CreatedBy { get; set; }

        [Newtonsoft.Json.JsonProperty("CreatedOn", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.DateTimeOffset? CreatedOn { get; set; }

        [Newtonsoft.Json.JsonProperty("UpdatedBy", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string UpdatedBy { get; set; }

        [Newtonsoft.Json.JsonProperty("UpdatedOn", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.DateTimeOffset? UpdatedOn { get; set; }

        [Newtonsoft.Json.JsonProperty("DisplayName", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string DisplayName { get; set; }

        [Newtonsoft.Json.JsonProperty("URL", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string URL { get; set; }

        [Newtonsoft.Json.JsonProperty("FileType", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string FileType { get; set; }

        [Newtonsoft.Json.JsonProperty("VedioURL", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string VedioURL { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static BrandResource FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<BrandResource>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public partial class PurchaseOrder
    {
        /// <summary>
        /// The purchase order number to be associated with the order once it is generated and to be used as a reference field for the Motor State customer to locate an order with later.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("PurchaseOrderNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string PurchaseOrderNumber { get; set; }

        /// <summary>
        /// A unique identifier tied to the order that can be used to detect duplicate order submission attempts.
        /// <br/>If a cart or other data entity is being submitted as an order, then an identifier tied to the cart should be passed with this
        /// <br/>request to ensure that duplicate requests are not processed
        /// </summary>
        [Newtonsoft.Json.JsonProperty("RequestId", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string RequestId { get; set; }

        /// <summary>
        /// The shipping method to be used when shipping the order.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("ShippingMethodCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string ShippingMethodCode { get; set; }

        /// <summary>
        /// This field will have the payment method like Credit Card,COD or On Account
        /// </summary>
        [Newtonsoft.Json.JsonProperty("PaymentMethodCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string PaymentMethodCode { get; set; }

        [Newtonsoft.Json.JsonProperty("CreditCardLast4", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string CreditCardLast4 { get; set; }

        /// <summary>
        /// The lines details with product and quantity amounts as well as line details
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Lines", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.Collections.Generic.ICollection<PurchaseOrderLine> Lines { get; set; }

        /// <summary>
        /// The address that the order will be shipped to. If an order is not a drop ship order, then only the ShipTo on the shipping address must be defined.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("DropShipAddress", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public Address DropShipAddress { get; set; }

        /// <summary>
        /// Special instructions to Motor State for processing the order.
        /// <br/>WARNING - This can delay the shipment of the order and should only be used when necessary
        /// </summary>
        [Newtonsoft.Json.JsonProperty("SpecialInstructions", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string SpecialInstructions { get; set; }

        /// <summary>
        /// Request that the shipment require a signature to be recieved
        /// </summary>
        [Newtonsoft.Json.JsonProperty("SignatureRequired", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? SignatureRequired { get; set; }

        /// <summary>
        /// Options necessary to consider for truck freight shipments
        /// </summary>
        [Newtonsoft.Json.JsonProperty("FreightOptions", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public FreightServices FreightOptions { get; set; }

        /// <summary>
        /// Contact information necessary for orders with shipping destinations outside of the US.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("InternationalContact", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public InternationalContact InternationalContact { get; set; }

        /// <summary>
        /// Pick Up Date is passed when shipping method is P-UP Ex. 2021-05-05 10:30 AM
        /// </summary>
        [Newtonsoft.Json.JsonProperty("PickUpDate", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.DateTimeOffset? PickUpDate { get; set; }

        /// <summary>
        /// If products are being purchased to fulfill an order originally taken from an online retail marketplace,
        /// <br/>this field can be used to pass the name of the online marketplace. Motorstate may waive generating
        /// <br/>tax on the order if the online retail marketplace is known to Motorstate to collect tax at the time of
        /// <br/>the retail sale.
        /// <br/>            
        /// <br/>            
        /// <br/>Currently the following names are accepted:
        /// <br/>Amazon
        /// <br/>Ebay
        /// <br/>Walmart
        /// <br/>            
        /// <br/>            
        /// <br/>The following abbreviations may also be used:
        /// <br/>Amazon = AMZ
        /// <br/>Ebay = EBY
        /// <br/>Walmart = WMT
        /// <br/>            
        /// <br/>            
        /// <br/>A warning will be returned during order creation if a RetailMarketplace is supplied, but the marketplace
        /// <br/>name (or abbreviation) supplied is not one that Motor State recognizes.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("RetailMarketplace", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string RetailMarketplace { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static PurchaseOrder FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<PurchaseOrder>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public partial class PurchaseOrderLine
    {
        /// <summary>
        /// The purchase order line number. This number is not guaranteed to match the resulting sales order number.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("LineNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public int? LineNumber { get; set; }

        /// <summary>
        /// The Motor State part number of the product requested on this line
        /// </summary>
        [Newtonsoft.Json.JsonProperty("PartNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string PartNumber { get; set; }

        /// <summary>
        /// The quantity requested for this product that should ship from Motor State inventory
        /// </summary>
        [Newtonsoft.Json.JsonProperty("QuantityShip", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public int? QuantityShip { get; set; }

        /// <summary>
        /// The quantity requested of this product that may ship once it is available and that will not ship directly from Motor State
        /// </summary>
        [Newtonsoft.Json.JsonProperty("QuantityBackOrder", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public int? QuantityBackOrder { get; set; }

        /// <summary>
        /// The type of back order requested for the QuantityBackOrder amount. Allowable values are:
        /// <br/>VDS: Vendor Drop Ship - The quantity will be shipped directly to the shipping destination from the Motor State's vendor for the product
        /// <br/>SOT: Special Order - Motor State will submit a purchase order for the quantity to the vendor and hold the inventory for release once it is received
        /// <br/>RBO: Regular Back Order - Motor State will submit a request for the necessary quantity with their next purchase order to that vendor and Motor State will hold the inventory for release once it is received from the vendor
        /// </summary>
        [Newtonsoft.Json.JsonProperty("BackOrderType", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string BackOrderType { get; set; }

        /// <summary>
        /// A comment to associate with this purchase order line
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Comment", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Comment { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static PurchaseOrderLine FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<PurchaseOrderLine>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public partial class Address
    {
        [Newtonsoft.Json.JsonProperty("Name", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Name { get; set; }

        [Newtonsoft.Json.JsonProperty("Contact", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Contact { get; set; }

        [Newtonsoft.Json.JsonProperty("Line1", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Line1 { get; set; }

        [Newtonsoft.Json.JsonProperty("Line2", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Line2 { get; set; }

        [Newtonsoft.Json.JsonProperty("City", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string City { get; set; }

        [Newtonsoft.Json.JsonProperty("State", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string State { get; set; }

        [Newtonsoft.Json.JsonProperty("PostalCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string PostalCode { get; set; }

        [Newtonsoft.Json.JsonProperty("Country", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Country { get; set; }

        [Newtonsoft.Json.JsonProperty("Phone", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Phone { get; set; }

        [Newtonsoft.Json.JsonProperty("FaxNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string FaxNumber { get; set; }

        [Newtonsoft.Json.JsonProperty("Email", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Email { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static Address FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<Address>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

    /// <summary>
    /// Options that are necessary to consider for truck freight shipments
    /// </summary>
 
    public partial class FreightServices
    {
        [Newtonsoft.Json.JsonProperty("LiftGateRequired", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? LiftGateRequired { get; set; }

        [Newtonsoft.Json.JsonProperty("ResidentialDelivery", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? ResidentialDelivery { get; set; }

        [Newtonsoft.Json.JsonProperty("CallBeforeDelivery", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? CallBeforeDelivery { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static FreightServices FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<FreightServices>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

    /// <summary>
    /// The contact information to use for international shipments when a contact name is required
    /// </summary>
 
    public partial class InternationalContact
    {
        [Newtonsoft.Json.JsonProperty("Name", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Name { get; set; }

        [Newtonsoft.Json.JsonProperty("PhoneNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string PhoneNumber { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static InternationalContact FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<InternationalContact>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public partial class Order
    {
        /// <summary>
        /// A unique identifier tied to the order that can be used to detect duplicate order submission attempts.
        /// <br/>If a cart or other data entity is being submitted as an order, then an identifier tied to the cart should be passed with this
        /// <br/>request to ensure that duplicate requests are not processed
        /// </summary>
        [Newtonsoft.Json.JsonProperty("RequestId", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string RequestId { get; set; }

        /// <summary>
        /// This is the Motor State issued customer number for a specific wholesale customer.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("CustomerNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public int? CustomerNumber { get; set; }

        /// <summary>
        /// This number is issued by Motor State and represents a specific approved shipping address if other than the main billing address.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("ShipTo", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string ShipTo { get; set; }

        /// <summary>
        /// The purchase order number to be associated with the order once it is generated and to be used as a reference field for the Motor State customer to locate an order with later.
        /// <br/>This must be unique and has a max field length of 512, although we strongly recommend you limit PurchaseOrderNumbers to 22 characters.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("PurchaseOrderNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string PurchaseOrderNumber { get; set; }

        /// <summary>
        /// The payment methods available for the customer account associated with the order submission or inquiry
        /// </summary>
        [Newtonsoft.Json.JsonProperty("AvailablePaymentMethods", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.Collections.Generic.ICollection<PaymentMethod> AvailablePaymentMethods { get; set; }

        /// <summary>
        /// The shipping method that will be used to ship the order
        /// <br/>PUPG	:	UPS Ground	
        /// <br/>PUP3	:	UPS 3 Day	
        /// <br/>PUP2	:	UPS 2 Day	
        /// <br/>PUP1	:	UPS 1 Day	
        /// <br/>PUPV	:	UPS Air-Saver	
        /// <br/>PUS1	:	UPS Saturday	
        /// <br/>PFXG	:	FedEx Ground	
        /// <br/>PFXH	:	FedEx Home	
        /// <br/>PFX1	:	FedEx 1 Day	
        /// <br/>PFX2	:	FedEx 2 Day	
        /// <br/>INTL	:	International	
        /// <br/>IRED	:	UPS Intl Red	
        /// <br/>ISAV	:	UPS Intl Saver	
        /// <br/>IBLU	:	UPS Intl Blue	
        /// <br/>TKPP	:	Truck Freight	
        /// <br/>P-UP	:	Pickup at Motor State	
        /// <br/>CBLU	:	UPS Expedited	
        /// <br/>CRED	:	UPS Express	
        /// <br/>CPRG	:	Ground Purolator	
        /// <br/>CPRA	:	Air Purolator	
        /// <br/>CPC1	:	Pickup at Purolator	
        /// <br/>CPC2	:	Pickup at Churchill	
        /// <br/>CTKP	:	Truck Prepaid	
        /// <br/>PFX3	:	FedEx 3 Day	
        /// <br/>PFXS	:	FedEx Saturday	
        /// <br/>PUPR	:	UPS Ground	
        /// <br/>PFXR	:	FedEx Ground	
        /// <br/>DELV	:	Motor State Delivery	
        /// <br/>PPSP	:	USPS - Priority Mail	
        /// <br/>CSTA	:	UPS Standard
        /// </summary>
        [Newtonsoft.Json.JsonProperty("ShippingMethodCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string ShippingMethodCode { get; set; }

        /// <summary>
        /// A description of the the shipping method that will be used to ship the order
        /// </summary>
        [Newtonsoft.Json.JsonProperty("ShippingMethod", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string ShippingMethod { get; set; }

        /// <summary>
        /// The customer's shipping cost to ship this order using the shipping method selected for this order
        /// </summary>
        [Newtonsoft.Json.JsonProperty("ShippingRate", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? ShippingRate { get; set; }

        /// <summary>
        /// If the order is to be drop shipped to an end customer instead of sent to a Motor State customer's address
        /// </summary>
        [Newtonsoft.Json.JsonProperty("IsDropShipment", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? IsDropShipment { get; set; }

        /// <summary>
        /// The fee applied to the order for drop shipping it to the end customer
        /// </summary>
        [Newtonsoft.Json.JsonProperty("DropShipmentFees", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? DropShipmentFees { get; set; }

        /// <summary>
        /// Canada Daily Shipment Fees is a consolidated fee for each shipping location and it is adding to the last order on end of the day
        /// </summary>
        [Newtonsoft.Json.JsonProperty("DailyShipmentFees", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? DailyShipmentFees { get; set; }

        /// <summary>
        /// The address that the order will be shipped to
        /// </summary>
        [Newtonsoft.Json.JsonProperty("ShippingAddress", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public Address ShippingAddress { get; set; }

        /// <summary>
        /// This field will have the payment method like Credit Card,COD or On Account
        /// <br/> ONACCOUNT
        /// <br/> CHECK
        /// <br/> COD
        /// <br/> CREDITCARD
        /// </summary>
        [Newtonsoft.Json.JsonProperty("PaymentMethodCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string PaymentMethodCode { get; set; }

        /// <summary>
        /// If the order is to be paid for by credit card, the last four digits of the credit card that will be used to pay for the order.
        /// <br/>To be used, these credit cards must already be on file with Motor State for the customer's account.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("CreditCardLast4", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string CreditCardLast4 { get; set; }

        /// <summary>
        /// Motor State's sales order number to refer to this order.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("OrderNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string OrderNumber { get; set; }

        /// <summary>
        /// Any sales tax applied to the order. In most cases this field will only be available after order submission and only for applicable customers.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("SalesTaxAmount", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? SalesTaxAmount { get; set; }

        /// <summary>
        /// The total amount that will be invoiced for this order. This includes the order subtotal as well as any taxes, shipping rates, and fees.
        /// <br/>This does not include the expected cost of shipping back orders that have not yet arrived, and does not include any fees from Motor State's vendors
        /// <br/>to special order or drop ship products as part of an order.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("InvoiceAmount", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? InvoiceAmount { get; set; }

        /// <summary>
        /// The order lines associated with this order
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Lines", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.Collections.Generic.ICollection<OrderLine> Lines { get; set; }

        /// <summary>
        /// Errors with processing the order which are not related to a specific product or line on the order. For example, account or shipping destination related issues are considered order header errors.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("HeaderErrors", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.Collections.Generic.ICollection<OrderCreateError> HeaderErrors { get; set; }

        /// <summary>
        /// A field provided as a convenience to signal that the order either has header errors or one or more order lines with an error.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("HasErrors", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? HasErrors { get; set; }

        /// <summary>
        /// Warnings are indications that Motor State had to change details of the request to generate a sales order.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Warnings", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.Collections.Generic.ICollection<OrderWarning> Warnings { get; set; }

        /// <summary>
        /// Tracking numbers associated with an order once it has been shipped.
        /// <br/>Tracking numbers will be returned as comma separated values
        /// </summary>
        [Newtonsoft.Json.JsonProperty("TrackingNumbers", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string TrackingNumbers { get; set; }

        /// <summary>
        /// A code representing the current status of the order
        /// <br/>0: Entered
        /// <br/>1: Submitted
        /// <br/>2: In Process
        /// <br/>3: Shipped
        /// <br/>4: Invoiced
        /// <br/>5: Paid
        /// <br/>9: Cancelled
        /// </summary>
        [Newtonsoft.Json.JsonProperty("StatusCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public int? StatusCode { get; set; }

        /// <summary>
        /// A description of the status code
        /// </summary>
        [Newtonsoft.Json.JsonProperty("StatusDescription", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string StatusDescription { get; set; }

        /// <summary>
        /// The shipping methods that are available for this order. This is calculated as part of an order inquiry and can be useful to provide options for rate shopping by shipping method.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("AvailableShippingMethodRates", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.Collections.Generic.ICollection<ShippingMethodRate> AvailableShippingMethodRates { get; set; }

        [Newtonsoft.Json.JsonProperty("CreatedDate", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.DateTimeOffset? CreatedDate { get; set; }

        /// <summary>
        /// The date that the order shipped
        /// </summary>
        [Newtonsoft.Json.JsonProperty("ShipDate", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.DateTimeOffset? ShipDate { get; set; }

        /// <summary>
        /// The date when the order was moved into the invoice status and an invoice document for the order was created
        /// </summary>
        [Newtonsoft.Json.JsonProperty("InvoiceDate", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.DateTimeOffset? InvoiceDate { get; set; }

        /// <summary>
        /// The type of transaction this order is. It can be a 'Sale' order, a 'Return', or a 'Correction'.
        /// <br/>Customers can only submit 'Sale' orders through the API, but can retreive details about other types of transaction
        /// <br/>using the API, with an order number.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("TransactionType", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string TransactionType { get; set; }

        /// <summary>
        /// The order Hold status
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Held", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? Held { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static Order FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<Order>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

    /// <summary>
    /// An available payment method that can be included in a purchase order when submitting or inquiring about an order
    /// </summary>
 
    public partial class PaymentMethod
    {
        /// <summary>
        /// The PaymentMethodCode that can be included in a purchase order when submitting or inquiring about an order
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Code", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Code { get; set; }

        /// <summary>
        /// A name for the PaymentMethodCode, such as for displaying the method name in a drop down list
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Description", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Description { get; set; }

        /// <summary>
        /// For payment methods that are credit cards, the last four digits of that credit card. 
        /// <br/>This is useful to distinguish credit cards when there is more than one credit card
        /// <br/>on file for the customers account.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("CreditCardLast4", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string CreditCardLast4 { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static PaymentMethod FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<PaymentMethod>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public partial class OrderLine
    {
        /// <summary>
        /// The total expected cost for the quantity of the part number requested to back order for this line.
        /// <br/>
        /// <br/>NOTE: Pricing percentage discounts applied for quantities greater than one can sometimes cause the actual
        /// <br/>price of a product be different than multiplying the price for a single item times the quantity requested.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("LineBackOrderTotal", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? LineBackOrderTotal { get; set; }

        /// <summary>
        /// The total expected cost for the quantity of the part number requested to ship now for this line.
        /// <br/>
        /// <br/>NOTE: Pricing percentage discounts applied for quantities greater than one can sometimes cause the actual
        /// <br/>price of a product be different than multiplying the price for a single item times the quantity requested.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("LineTotal", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? LineTotal { get; set; }

        [Newtonsoft.Json.JsonProperty("LineNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public int? LineNumber { get; set; }

        /// <summary>
        /// The Motor State unique identifier for a product.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("PartNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string PartNumber { get; set; }

        /// <summary>
        /// The quantity of the product that is desired for this order line that the customer would like to be shipped directly from warehouse inventory
        /// </summary>
        [Newtonsoft.Json.JsonProperty("QuantityShip", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public int? QuantityShip { get; set; }

        /// <summary>
        /// The quantity of the product that can be fulfilled by waiting for Motor States next order from the vendor or manufacturer that provides this product.
        /// <br/>Backordered quantities are not paid for with the order that they are originally submitted on. Instead, a new suffix order is created once the quantity is
        /// <br/>available at Motor State, and then the order is paid for and shipped once the customer releases that order.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("QuantityBackOrder", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public int? QuantityBackOrder { get; set; }

        /// <summary>
        /// The quantity that Motor State has available in stock.
        /// <br/>This number will be returned as 100 when the quantity available is greater than 100 and the amount requested is less than 100.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("QuantityAvailable", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public int? QuantityAvailable { get; set; }

        /// <summary>
        /// For a line that has been backordered, the type of backorder that was done.
        /// <br/>This can be one of three types:
        /// <br/>VDS: Vendor Drop Ship - The quantity will be shipped directly to the shipping destination from the Motor State's vendor for the product
        /// <br/>SOT: Special Order - Motor State will submit a purchase order for the quantity to the vendor and hold the inventory for release once it is received
        /// <br/>RBO: Regular Back Order - Motor State will submit a request for the necessary quantity with their next purchase order to that vendor and Motor State will hold the inventory for release once it is received from the vendor
        /// </summary>
        [Newtonsoft.Json.JsonProperty("BackOrderType", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string BackOrderType { get; set; }

        /// <summary>
        /// The price of the product to the customer for the quantity requested for this order
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Price", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? Price { get; set; }

        /// <summary>
        /// Any tax, if applicable, associated with this quantity of product for this order line.
        /// <br/>This value is only populated for orders that have been submitted and only for relevant customers.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("TaxAmount", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? TaxAmount { get; set; }

        /// <summary>
        /// Any validation errors with this product quantity on this order for this line.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Errors", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.Collections.Generic.ICollection<OrderLineError> Errors { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static OrderLine FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<OrderLine>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

    /// <summary>
    /// An error that was encountered when attempting to create an order. If you are attempting to create error handling logic on the consuming end of this
    /// <br/>service then you will want to use the ErrorCode instead of the error message for conditional logic, as the error message may be modified over time for
    /// <br/>clarity or other non-functional reasons.
    /// </summary>
 
    public partial class OrderCreateError
    {
        /// <summary>
        /// An error message describing the error that was enountered when attempting to create the order.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Message", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Message { get; set; }

        /// <summary>
        /// The code that represents the error condition that was encountered when attempting to create an order. Referencing the error code is
        /// <br/>more reliable than referencing the error message, as the contents of the error message may be modified over time for clarity.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Code", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public OrderCreateErrorCode? Code { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static OrderCreateError FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<OrderCreateError>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public partial class OrderWarning
    {
        [Newtonsoft.Json.JsonProperty("Code", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public OrderWarningCode? Code { get; set; }

        [Newtonsoft.Json.JsonProperty("Message", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Message { get; set; }

        [Newtonsoft.Json.JsonProperty("PartNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string PartNumber { get; set; }

        [Newtonsoft.Json.JsonProperty("LineNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public int? LineNumber { get; set; }

        [Newtonsoft.Json.JsonProperty("Actual", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Actual { get; set; }

        [Newtonsoft.Json.JsonProperty("Expected", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Expected { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static OrderWarning FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<OrderWarning>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public partial class ShippingMethodRate
    {
        /// <summary>
        /// The code of the shipping service
        /// </summary>
        [Newtonsoft.Json.JsonProperty("ShippingMethodCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string ShippingMethodCode { get; set; }

        /// <summary>
        /// The name of the shipping service
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Description", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Description { get; set; }

        /// <summary>
        /// The contribution to the shipping rate amount that comes from vendor drop ship rates and fees
        /// </summary>
        [Newtonsoft.Json.JsonProperty("VendorRate", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? VendorRate { get; set; }

        /// <summary>
        /// The total amount the customer would be expected to pay for the shipping of this order.
        /// <br/>This is the sum of the base rates and fees for each package and/or pallet.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Rate", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? Rate { get; set; }

        /// <summary>
        /// The DropShipmentFees would be expected to pay for the shipping of this order.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("DropShipmentFees", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? DropShipmentFees { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static ShippingMethodRate FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<ShippingMethodRate>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public partial class OrderLineError
    {
        /// <summary>
        /// An error message describing the error of the order.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Message", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Message { get; set; }

        /// <summary>
        /// The code that represents the error condition that was encountered for the order.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Code", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public OrderLineErrorCode? Code { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static OrderLineError FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<OrderLineError>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public partial class OrderResponse
    {
        [Newtonsoft.Json.JsonProperty("OrderNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string OrderNumber { get; set; }

        [Newtonsoft.Json.JsonProperty("Found", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? Found { get; set; }

        [Newtonsoft.Json.JsonProperty("Order", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public Order Order { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static OrderResponse FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<OrderResponse>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public partial class OrderOptions
    {
        [Newtonsoft.Json.JsonProperty("PaymentMethods", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.Collections.Generic.ICollection<PaymentMethod> PaymentMethods { get; set; }

        [Newtonsoft.Json.JsonProperty("ShippingMethods", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.Collections.Generic.ICollection<ShippingMethod> ShippingMethods { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static OrderOptions FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<OrderOptions>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

    /// <summary>
    /// An available shipping method that can be included in a purchase order when submitting or inquiring about an order
    /// </summary>
 
    public partial class ShippingMethod
    {
        /// <summary>
        /// The ShippingMethodCode that can be included in a purchase order when submitting or inquiring about an order
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Code", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Code { get; set; }

        /// <summary>
        /// A name for the ShippingMethodCode, such as for displaying the method name in a drop down list
        /// </summary>
        [Newtonsoft.Json.JsonProperty("Description", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Description { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static ShippingMethod FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<ShippingMethod>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public partial class CreditCardTransaction
    {
        /// <summary>
        /// Motor State's sales order number to refer to this order.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("InvoiceNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string InvoiceNumber { get; set; }

        /// <summary>
        /// CreditCard Transaction Date
        /// </summary>
        [Newtonsoft.Json.JsonProperty("CreditCardTransactionDate", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.DateTimeOffset? CreditCardTransactionDate { get; set; }

        /// <summary>
        /// Order Created Date
        /// </summary>
        [Newtonsoft.Json.JsonProperty("OrderCreatedDate", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.DateTimeOffset? OrderCreatedDate { get; set; }

        /// <summary>
        /// The purchase order number to be associated with the order once it is generated and to be used as a reference field for the Motor State customer.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("PurchaseOrderNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string PurchaseOrderNumber { get; set; }

        /// <summary>
        /// Credit card number last 4 digits
        /// </summary>
        [Newtonsoft.Json.JsonProperty("CardNoLast4", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string CardNoLast4 { get; set; }

        /// <summary>
        /// SaleAmount
        /// </summary>
        [Newtonsoft.Json.JsonProperty("SaleAmount", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? SaleAmount { get; set; }

        /// <summary>
        /// A code representing the current status of the order
        /// <br/>0: Entered
        /// <br/>1: Submitted
        /// <br/>2: In Process
        /// <br/>3: Shipped
        /// <br/>4: Invoiced
        /// <br/>5: Paid
        /// <br/>9: Cancelled
        /// </summary>
        [Newtonsoft.Json.JsonProperty("OrderStatusCode", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public int? OrderStatusCode { get; set; }

        /// <summary>
        /// A description of the Order status code
        /// </summary>
        [Newtonsoft.Json.JsonProperty("OrderStatus", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string OrderStatus { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static CreditCardTransaction FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<CreditCardTransaction>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public partial class ProductResponse
    {
        [Newtonsoft.Json.JsonProperty("Found", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? Found { get; set; }

        [Newtonsoft.Json.JsonProperty("PartNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string PartNumber { get; set; }

        [Newtonsoft.Json.JsonProperty("Product", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public Product Product { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static ProductResponse FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<ProductResponse>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

    /// <summary>
    /// Product data priced and processed for a customer account
    /// </summary>
 
    public partial class Product
    {
        /// <summary>
        /// The identifer for the product. This is treated as unique in our system.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("PartNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string PartNumber { get; set; }

        [Newtonsoft.Json.JsonProperty("VendorPartNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string VendorPartNumber { get; set; }

        [Newtonsoft.Json.JsonProperty("SupersedePartNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string SupersedePartNumber { get; set; }

        [Newtonsoft.Json.JsonProperty("Status", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public ProductStatus? Status { get; set; }

        /// <summary>
        /// Whether or not this product is normally stocked by Motor State
        /// </summary>
        [Newtonsoft.Json.JsonProperty("IsStocking", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? IsStocking { get; set; }

        [Newtonsoft.Json.JsonProperty("ShortDescription", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string ShortDescription { get; set; }

        [Newtonsoft.Json.JsonProperty("Quantity", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public int? Quantity { get; set; }

        [Newtonsoft.Json.JsonProperty("CustomerPrice", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? CustomerPrice { get; set; }

        [Newtonsoft.Json.JsonProperty("CustomerPriceNonPromotional", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? CustomerPriceNonPromotional { get; set; }

        [Newtonsoft.Json.JsonProperty("BasePrice", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? BasePrice { get; set; }

        [Newtonsoft.Json.JsonProperty("ListPrice", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? ListPrice { get; set; }

        [Newtonsoft.Json.JsonProperty("MapPrice", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? MapPrice { get; set; }

        [Newtonsoft.Json.JsonProperty("IsMapRestricted", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? IsMapRestricted { get; set; }

        [Newtonsoft.Json.JsonProperty("CanSpecialOrder", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? CanSpecialOrder { get; set; }

        [Newtonsoft.Json.JsonProperty("CanDropShip", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? CanDropShip { get; set; }

        [Newtonsoft.Json.JsonProperty("SpecialOrderCharge", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? SpecialOrderCharge { get; set; }

        [Newtonsoft.Json.JsonProperty("DropShipCharge", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public double? DropShipCharge { get; set; }

        [Newtonsoft.Json.JsonProperty("SpecialOrderDetails", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string SpecialOrderDetails { get; set; }

        [Newtonsoft.Json.JsonProperty("MotorStateNotes", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string MotorStateNotes { get; set; }

        [Newtonsoft.Json.JsonProperty("CanRegularBackOrder", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? CanRegularBackOrder { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static Product FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<Product>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public partial class ProductAvailability
    {
        /// <summary>
        /// PartNumber
        /// </summary>
        [Newtonsoft.Json.JsonProperty("PartNumber", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string PartNumber { get; set; }

        /// <summary>
        /// Last updated date time
        /// </summary>
        [Newtonsoft.Json.JsonProperty("UpdatedOn", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.DateTimeOffset? UpdatedOn { get; set; }

        /// <summary>
        /// Quantity available
        /// </summary>
        [Newtonsoft.Json.JsonProperty("QuantityAvailable", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public int? QuantityAvailable { get; set; }

        /// <summary>
        /// Status type of the PartNumber. S - Stocking, O - order as needed, X - discontinued
        /// </summary>
        [Newtonsoft.Json.JsonProperty("StatusType", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string StatusType { get; set; }

        /// <summary>
        /// Is the product is deleted
        /// </summary>
        [Newtonsoft.Json.JsonProperty("IsDeleted", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public bool? IsDeleted { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static ProductAvailability FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<ProductAvailability>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public partial class ShippingEstimateResult
    {
        [Newtonsoft.Json.JsonProperty("ShippingMethodRates", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.Collections.Generic.ICollection<ShippingMethodRate> ShippingMethodRates { get; set; }

        [Newtonsoft.Json.JsonProperty("Errors", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public System.Collections.Generic.ICollection<ShippingEstimateError> Errors { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static ShippingEstimateResult FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<ShippingEstimateResult>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public partial class ShippingEstimateError
    {
        [Newtonsoft.Json.JsonProperty("Message", Required = Newtonsoft.Json.Required.Default, NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string Message { get; set; }

        public string ToJson()
        {

            return Newtonsoft.Json.JsonConvert.SerializeObject(this, new Newtonsoft.Json.JsonSerializerSettings());

        }
        public static ShippingEstimateError FromJson(string data)
        {

            return Newtonsoft.Json.JsonConvert.DeserializeObject<ShippingEstimateError>(data, new Newtonsoft.Json.JsonSerializerSettings());

        }

    }

 
    public enum OrderCreateErrorCode
    {

        _0 = 0,

        _1 = 1,

        _2 = 2,

        _3 = 3,

        _4 = 4,

        _5 = 5,

        _6 = 6,

        _7 = 7,

        _8 = 8,

        _9 = 9,

        _10 = 10,

        _11 = 11,

        _12 = 12,

        _13 = 13,

        _14 = 14,

        _15 = 15,

        _16 = 16,

        _17 = 17,

        _18 = 18,

        _19 = 19,

        _20 = 20,

        _21 = 21,

        _22 = 22,

        _23 = 23,

        _24 = 24,

        _25 = 25,

        _26 = 26,

        _27 = 27,

        _28 = 28,

        _29 = 29,

        _30 = 30,

        _31 = 31,

        _32 = 32,

        _33 = 33,

        _34 = 34,

        _35 = 35,

        _36 = 36,

        _37 = 37,

        _38 = 38,

        _39 = 39,

        _40 = 40,

        _41 = 41,

        _42 = 42,

        _43 = 43,

        _44 = 44,

        _45 = 45,

        _46 = 46,

        _47 = 47,

        _48 = 48,

        _49 = 49,

        _50 = 50,

        _51 = 51,

        _52 = 52,

        _53 = 53,

        _54 = 54,

        _55 = 55,

        _56 = 56,

        _57 = 57,

        _58 = 58,

    }

 
    public enum OrderWarningCode
    {

        _0 = 0,

        _1 = 1,

        _2 = 2,

        _3 = 3,

        _4 = 4,

        _5 = 5,

        _6 = 6,

        _7 = 7,

        _8 = 8,

    }

 
    public enum OrderLineErrorCode
    {

        _0 = 0,

        _1 = 1,

        _2 = 2,

        _3 = 3,

        _4 = 4,

        _5 = 5,

        _6 = 6,

        _7 = 7,

        _8 = 8,

        _9 = 9,

        _10 = 10,

        _11 = 11,

        _12 = 12,

        _13 = 13,

        _14 = 14,

        _15 = 15,

        _16 = 16,

        _17 = 17,

        _18 = 18,

        _19 = 19,

        _20 = 20,

        _21 = 21,

        _22 = 22,

        _23 = 23,

        _24 = 24,

        _25 = 25,

        _26 = 26,

        _27 = 27,

        _28 = 28,

        _29 = 29,

        _30 = 30,

        _31 = 31,

        _32 = 32,

        _33 = 33,

        _34 = 34,

        _35 = 35,

        _36 = 36,

        _37 = 37,

        _38 = 38,

        _39 = 39,

        _40 = 40,

        _41 = 41,

        _42 = 42,

        _43 = 43,

        _44 = 44,

        _45 = 45,

        _46 = 46,

        _47 = 47,

        _48 = 48,

        _49 = 49,

        _50 = 50,

        _51 = 51,

        _52 = 52,

        _53 = 53,

        _54 = 54,

        _55 = 55,

        _56 = 56,

        _57 = 57,

        _58 = 58,

    }

 
    public enum ProductStatus
    {

        _0 = 0,

        _1 = 1,

        _2 = 2,

        _3 = 3,

        _4 = 4,

        _5 = 5,

        _6 = 6,

    }

}

 
#pragma warning restore CS8603 // Possible null reference return.
#pragma warning restore CS8618