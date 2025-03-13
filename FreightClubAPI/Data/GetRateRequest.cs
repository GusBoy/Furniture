using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FreightClubApi.Data
{

    public class GetRateRequest
    {
        public string OrderReferenceID { get; set; }
        public string PickupDate { get; set; }
        public Dropofflocation DropOffLocation { get; set; }
        public Pickuplocation PickupLocation { get; set; }
        public Totaldeclaredvalue TotalDeclaredValue { get; set; }
        public string[] Accessorials { get; set; }
        public Box[] Boxes { get; set; }
        public Pallet[] Pallets { get; set; }
        public string ServiceLevel { get; set; }
        public string[] RateServiceOptionTypes { get; set; }
    }

    public class Dropofflocation
    {
        public string Address1 { get; set; }
        public string Address2 { get; set; }
        public string ProvinceState { get; set; }
        public string City { get; set; }
        public string ZipCode { get; set; }
        public string Country { get; set; }
        public string LocationType { get; set; }
        public string LocationName { get; set; }
        public string ContactType { get; set; }
        public bool DeliveryAppointment { get; set; }
        public string EarliestPickup { get; set; }
        public string LatestPickup { get; set; }
        public string EarliestDropOff { get; set; }
        public string LatestDropOff { get; set; }
        public string ReferenceNumber { get; set; }
    }

    public class Pickuplocation
    {
        public string Address1 { get; set; }
        public string Address2 { get; set; }
        public string ProvinceState { get; set; }
        public string City { get; set; }
        public string ZipCode { get; set; }
        public string Country { get; set; }
        public string LocationType { get; set; }
        public string LocationName { get; set; }
        public string ContactType { get; set; }
        public bool DeliveryAppointment { get; set; }
        public string EarliestPickup { get; set; }
        public string LatestPickup { get; set; }
        public string EarliestDropOff { get; set; }
        public string LatestDropOff { get; set; }
        public string ReferenceNumber { get; set; }
    }

    public class Totaldeclaredvalue
    {
        public float Value { get; set; }
        public string Unit { get; set; }
    }

    public class Box
    {
        public string Description { get; set; }
        public string Sku { get; set; }
        public string UPCCode { get; set; }
        public string FreightClass { get; set; }
        public int Quantity { get; set; }
        public string Condition { get; set; }
        public Declaredvalue DeclaredValue { get; set; }
        public Category Category { get; set; }
        public Dimension Dimension { get; set; }
        public Weight Weight { get; set; }
        public string[] AddOns { get; set; }
    }

    public class Declaredvalue
    {
        public float Value { get; set; }
        public string Unit { get; set; }
    }
    /// <summary>
    //  340">Appliances
    //  341">Curio Cabinet
                                    //342  Electronics
                                    //344  Mattress
                                    //345  Upholstery / Patio Furniture
                                    //346  Vanity
                                    //610  Cased Goods Furniture(Dressers, beds, etc)
                                    //611  Ready To Assemble Furniture(Sauder, Southshore, IKEA)
                                    //612  Exercise Equipment
                                    //613  In-Home Medical Equipment
                                    //614  General Commodity
                                    //347  Other
                                    //1156 Non-Boxed(Bagged, Rolled or Drum Items)
                                    //1169 Boxed Mattress
                                    //1183 Safe/Vault
                                    //1186 Artwork
                                    //1187 Hazardous Material
                                    //Televisions 1153_2 Under 75"   1153_1 75" or Greater

    /// </summary>
    public class Category
    {
        public string ID { get; set; }
        public string SubCategory { get; set; }
    }

    public class Dimension
    {
        public string Unit { get; set; }
        public float Length { get; set; }
        public float Width { get; set; }
        public float Height { get; set; }
    }

    public class Weight
    {
        public float Value { get; set; }
        public string Unit { get; set; }
    }

    public class Pallet
    {
        public string Description { get; set; }
        public string Sku { get; set; }
        public string UPCCode { get; set; }
        public string FreightClass { get; set; }
        public int Quantity { get; set; }
        public int CartonCount { get; set; }
        public string Condition { get; set; }
        public bool DoNotStack { get; set; }
        public Declaredvalue DeclaredValue { get; set; }
        public string[] Categories { get; set; }
        public Dimension Dimension { get; set; }
        public Weight Weight { get; set; }
        public string LTLParcelPackageType { get; set; }
        public string[] AddOns { get; set; }
    }

     

    

}
