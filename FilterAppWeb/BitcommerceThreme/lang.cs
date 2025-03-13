using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace FilterAppWeb.BitcommerceThreme
{
    public class lang
    {
    }


    public class Rootobject
    {
        public Header header { get; set; }
        public Footer footer { get; set; }
        public Home home { get; set; }
        public Blog blog { get; set; }
        public Unavailable unavailable { get; set; }
        public Brands brands { get; set; }
        public Categories categories { get; set; }
        public Checkout checkout { get; set; }
        public Cart cart { get; set; }
        public Common common { get; set; }
        public Compare compare { get; set; }
        public Category category { get; set; }
        public Brand brand { get; set; }
        public Gift_Certificate gift_certificate { get; set; }
        public Create_Account create_account { get; set; }
        public Login login { get; set; }
        public Reset_Password reset_password { get; set; }
        public Account account { get; set; }
        public Page page { get; set; }
        public Forms forms { get; set; }
        public Products1 products { get; set; }
        public Invoice invoice { get; set; }
        public Newsletter newsletter { get; set; }
        public Social social { get; set; }
        public Errors errors { get; set; }
        public Search2 search { get; set; }
        public Page_Not_Found page_not_found { get; set; }
        public Server_Error server_error { get; set; }
        public Forbidden forbidden { get; set; }
        public Sitemap sitemap { get; set; }
        public Text_Truncate text_truncate { get; set; }
        public Maintenance maintenance { get; set; }
        public Carousel carousel { get; set; }
        public Validation_Messages validation_messages { get; set; }
        public Validation_Fallback_Messages validation_fallback_messages { get; set; }
        public Validation_Default_Messages validation_default_messages { get; set; }
        public Page_Builder page_builder { get; set; }
        public Consent_Manager consent_manager { get; set; }
    }

    public class Header
    {
        public string welcome_back { get; set; }
        public string skip_to_main { get; set; }
    }

    public class Footer
    {
        public string title { get; set; }
        public string brands { get; set; }
        public string navigate { get; set; }
        public string info { get; set; }
        public string categories { get; set; }
        public string call_us { get; set; }
        public string powered_by { get; set; }
    }

    public class Home
    {
        public string heading { get; set; }
    }

    public class Blog
    {
        public string recent_posts { get; set; }
        public string label { get; set; }
        public string posted_by { get; set; }
        public string read_more { get; set; }
    }

    public class Unavailable
    {
        public string hibernation_title { get; set; }
        public string hibernation_message { get; set; }
        public string maintenance_title { get; set; }
        public string maintenance_message { get; set; }
    }

    public class Brands
    {
        public string no_products { get; set; }
    }

    public class Categories
    {
        public string no_products { get; set; }
    }

    public class Checkout
    {
        public string title { get; set; }
    }

    public class Cart
    {
        public string nav_aria_label { get; set; }
        public string continue_shopping { get; set; }
        public string items { get; set; }
        public Checkout1 checkout { get; set; }
        public Preview preview { get; set; }
        public string label { get; set; }
        public string is_empty { get; set; }
        public string invalid_entry_message { get; set; }
        public string coupon_code { get; set; }
        public string discount { get; set; }
        public string included_in_total { get; set; }
        public string remove_file { get; set; }
        public string freeshipping { get; set; }
        public string reconfigure_product { get; set; }
        public string shipping_peritem { get; set; }
        public string remove_item { get; set; }
        public string confirm_delete { get; set; }
        public Coupons coupons { get; set; }
        public Gift_Certificates gift_certificates { get; set; }
        public Shipping_Estimator shipping_estimator { get; set; }
        public Gift_Wrapping gift_wrapping { get; set; }
        public Added_To_Cart added_to_cart { get; set; }
    }

    public class Checkout1
    {
        public Address address { get; set; }
        public string button { get; set; }
        public string empty_cart { get; set; }
        public string title { get; set; }
        public string item { get; set; }
        public string price { get; set; }
        public string quantity { get; set; }
        public string total { get; set; }
        public string subtotal { get; set; }
        public string enter_code { get; set; }
        public string gift_wrapping { get; set; }
        public string shipping { get; set; }
        public string grand_total { get; set; }
        public string select { get; set; }
        public string update { get; set; }
    }

    public class Address
    {
        public string multiple { get; set; }
        public string or { get; set; }
    }

    public class Preview
    {
        public string checkout_now { get; set; }
        public string checkout_multiple { get; set; }
        public string view_cart { get; set; }
    }

    public class Coupons
    {
        public string empty_error { get; set; }
        public string cancel { get; set; }
        public string add_code { get; set; }
        public string add_coupon { get; set; }
        public string button { get; set; }
        public string coupon_code { get; set; }
        public string code_label { get; set; }
        public string remove { get; set; }
    }

    public class Gift_Certificates
    {
        public string change_gift_certificate { get; set; }
        public string add_cert_code { get; set; }
        public string gift_certificate { get; set; }
        public string code_label { get; set; }
        public string cert_code { get; set; }
        public string remove { get; set; }
    }

    public class Shipping_Estimator
    {
        public string add_info { get; set; }
        public string cancel { get; set; }
        public string select_a_country { get; set; }
        public string select_a_state { get; set; }
        public string estimate_shipping { get; set; }
        public string suburb_city { get; set; }
        public string zip_postal_code { get; set; }
        public string free_shipping { get; set; }
        public string hide_ups_rates { get; set; }
        public string show_ups_rates { get; set; }
        public string empty_country_error { get; set; }
        public string empty_province_error { get; set; }
    }

    public class Gift_Wrapping
    {
        public string title { get; set; }
        public string add { get; set; }
        public string change { get; set; }
        public string remove { get; set; }
        public string choose_how { get; set; }
        public string option_same { get; set; }
        public string item_single { get; set; }
        public string item_multiple { get; set; }
        public string option_different { get; set; }
        public string choose_type { get; set; }
        public string gift_message { get; set; }
        public string remove_confirm { get; set; }
        public string preview { get; set; }
    }

    public class Added_To_Cart
    {
        public string what_next { get; set; }
        public string your_cart_contains { get; set; }
        public string proceed_to_checkout { get; set; }
        public string order_subtotal { get; set; }
        public string continue_shopping { get; set; }
        public string view_or_edit_cart { get; set; }
        public string you_might_also_like { get; set; }
    }

    public class Common
    {
        public string store_credit { get; set; }
        public string store_credit_overview { get; set; }
        public string generic_error { get; set; }
        public string currency { get; set; }
        public string currency_switch_promotion { get; set; }
        public string newsletter_signup { get; set; }
        public string form_submit { get; set; }
        public string no_preference { get; set; }
        public string other_details { get; set; }
        public string required { get; set; }
        public string optional { get; set; }
        public string email_address { get; set; }
        public string edit { get; set; }
        public string not_applicable { get; set; }
        public string no { get; set; }
        public string yes { get; set; }
        public string from { get; set; }
        public string to { get; set; }
        public string ok { get; set; }
        public string cancel { get; set; }
        public string close { get; set; }
        public string or { get; set; }
        public string and { get; set; }
        public string compare { get; set; }
        public string change { get; set; }
        public string sign_up { get; set; }
        public string login { get; set; }
        public string login_for_pricing { get; set; }
        public string logout { get; set; }
        public string account { get; set; }
        public string cart { get; set; }
        public string search { get; set; }
        public string gift_cert { get; set; }
        public string save { get; set; }
        public string share { get; set; }
        public string delete { get; set; }
        public string _public { get; set; }
        public string _private { get; set; }
        public string view_all { get; set; }
        public string all { get; set; }
        public Paginator paginator { get; set; }
        public string prices_are_in { get; set; }
        public string previous { get; set; }
        public string next { get; set; }
        public Sorter sorter { get; set; }
        public string loading { get; set; }
        public string month { get; set; }
        public string day { get; set; }
        public string year { get; set; }
        public Short_Months short_months { get; set; }
    }

    public class Paginator
    {
        public string page_of { get; set; }
    }

    public class Sorter
    {
        public string relevance { get; set; }
        public string sort_by { get; set; }
        public string featured { get; set; }
        public string top_sellers { get; set; }
        public string newest { get; set; }
        public string alpha_asc { get; set; }
        public string alpha_desc { get; set; }
        public string reviews { get; set; }
        public string price_asc { get; set; }
        public string price_desc { get; set; }
    }

    public class Short_Months
    {
        public string _1 { get; set; }
        public string _2 { get; set; }
        public string _3 { get; set; }
        public string _4 { get; set; }
        public string _5 { get; set; }
        public string _6 { get; set; }
        public string _7 { get; set; }
        public string _8 { get; set; }
        public string _9 { get; set; }
        public string _10 { get; set; }
        public string _11 { get; set; }
        public string _12 { get; set; }
    }

    public class Compare
    {
        public string button { get; set; }
        public string header { get; set; }
        public string remove { get; set; }
        public string no_remove { get; set; }
        public string add_to_cart { get; set; }
        public string no_compare { get; set; }
    }

    public class Category
    {
        public string label { get; set; }
        public string shop_by_price { get; set; }
        public string shop_by_price_range_aria { get; set; }
        public string filter_price_range { get; set; }
        public string add_cart_announcement { get; set; }
        public string reset { get; set; }
        public string filter_reset_announcement { get; set; }
        public string filter_select_announcement { get; set; }
        public View_All view_all { get; set; }
    }

    public class View_All
    {
        public string name { get; set; }
    }

    public class Brand
    {
        public string label { get; set; }
        public string view_brands { get; set; }
    }

    public class Gift_Certificate
    {
        public string heading { get; set; }
        public Purchase purchase { get; set; }
        public Redeem redeem { get; set; }
        public Balance balance { get; set; }
    }

    public class Purchase
    {
        public string heading { get; set; }
    }

    public class Redeem
    {
        public string heading { get; set; }
        public string intro { get; set; }
        public string item1 { get; set; }
        public string item2 { get; set; }
        public string item3 { get; set; }
        public string item4 { get; set; }
    }

    public class Balance
    {
        public string heading { get; set; }
        public string intro { get; set; }
    }

    public class Create_Account
    {
        public string heading { get; set; }
        public Created created { get; set; }
        public string recaptcha_title { get; set; }
    }

    public class Created
    {
        public string heading { get; set; }
        public string intro { get; set; }
        public string _continue { get; set; }
    }

    public class Login
    {
        public string heading { get; set; }
        public string field_email { get; set; }
        public string field_password { get; set; }
        public string submit_value { get; set; }
        public string forgot_password { get; set; }
        public New_Customer new_customer { get; set; }
    }

    public class New_Customer
    {
        public string heading { get; set; }
        public string intro { get; set; }
        public string fact1 { get; set; }
        public string fact2 { get; set; }
        public string fact3 { get; set; }
        public string fact4 { get; set; }
        public string fact5 { get; set; }
        public string create_account { get; set; }
    }

    public class Reset_Password
    {
        public string heading { get; set; }
        public string intro { get; set; }
    }

    public class Account
    {
        public string breadcrumb { get; set; }
        public Nav nav { get; set; }
        public Mobile_Nav mobile_nav { get; set; }
        public Addresses addresses { get; set; }
        public Messages messages { get; set; }
        public Orders orders { get; set; }
        public Payment_Methods payment_methods { get; set; }
        public Returns returns { get; set; }
        public Settings settings { get; set; }
        public Recent_Items recent_items { get; set; }
        public Wishlists wishlists { get; set; }
    }

    public class Nav
    {
        public string overview { get; set; }
        public string orders { get; set; }
        public string returns { get; set; }
        public string messages { get; set; }
        public string wishlists { get; set; }
        public string recently_viewed { get; set; }
        public string settings { get; set; }
        public string addresses { get; set; }
        public string payment_methods { get; set; }
    }

    public class Mobile_Nav
    {
        public string messages { get; set; }
        public string wishlists { get; set; }
    }

    public class Addresses
    {
        public string heading { get; set; }
        public string add_heading { get; set; }
        public string primary { get; set; }
        public string phone { get; set; }
        public string new_address { get; set; }
        public string no_addresses { get; set; }
    }

    public class Messages
    {
        public string heading { get; set; }
        public string customer_said { get; set; }
        public string merchant_said { get; set; }
    }

    public class Orders
    {
        public string heading { get; set; }
        public string none { get; set; }
        public Return _return { get; set; }
        public string gift_wrapping { get; set; }
        public string refunded { get; set; }
        public string refunded_quantity { get; set; }
        public string return_item { get; set; }
        public string return_items { get; set; }
        public string order_placed { get; set; }
        public string last_update { get; set; }
        public List list { get; set; }
        public Details details { get; set; }
        public Downloads downloads { get; set; }
    }

    public class Return
    {
        public string already_returned { get; set; }
        public string back_button { get; set; }
        public string order_item { get; set; }
        public string item_price { get; set; }
        public string quantity { get; set; }
        public string why { get; set; }
        public string reason { get; set; }
        public string action { get; set; }
        public string comments { get; set; }
    }

    public class List
    {
        public string order_number { get; set; }
        public string product_details { get; set; }
    }

    public class Details
    {
        public string heading { get; set; }
        public string order_contents { get; set; }
        public string ship_to { get; set; }
        public string ship_to_multi { get; set; }
        public string ship_to_multi_text { get; set; }
        public string bill_to { get; set; }
        public string how_to_pay { get; set; }
        public string order_details { get; set; }
        public string order_total { get; set; }
        public string order_status { get; set; }
        public string payment_date { get; set; }
        public string payment_method { get; set; }
        public string comments { get; set; }
        public string download_items { get; set; }
        public string card_ending { get; set; }
        public Shipments shipments { get; set; }
        public string actions { get; set; }
        public string reorder { get; set; }
        public string _return { get; set; }
        public string pickup { get; set; }
        public string pickup_method { get; set; }
        public string in_store_pickup { get; set; }
        public string print_invoice { get; set; }
        public string phone { get; set; }
        public string email { get; set; }
        public string opening_hours { get; set; }
    }

    public class Shipments
    {
        public string date { get; set; }
        public string method { get; set; }
        public string link { get; set; }
        public string header { get; set; }
    }

    public class Downloads
    {
        public string heading { get; set; }
        public string download_files_below { get; set; }
        public string expired_content { get; set; }
        public string days_remaining { get; set; }
        public string downloads_remaining { get; set; }
        public string days_or_downloads { get; set; }
        public string remaining { get; set; }
    }

    public class Payment_Methods
    {
        public string heading { get; set; }
        public string payment_method { get; set; }
        public string billing_address { get; set; }
        public string card_ending_in { get; set; }
        public string card_expiry { get; set; }
        public string new_payment_method { get; set; }
        public string no_methods { get; set; }
        public string name_on_card { get; set; }
        public string credit_card_number { get; set; }
        public string expiration { get; set; }
        public string cvv { get; set; }
        public Card_Types card_types { get; set; }
        public string paypal { get; set; }
        public Billing_Address_Labels billing_address_labels { get; set; }
    }

    public class Card_Types
    {
        public string american_express { get; set; }
        public string credit_card { get; set; }
        public string dankort { get; set; }
        public string diners { get; set; }
        public string discover { get; set; }
        public string jcb { get; set; }
        public string maestro { get; set; }
        public string mastercard { get; set; }
        public string visa { get; set; }
    }

    public class Billing_Address_Labels
    {
        public string address_line_1 { get; set; }
        public string address_line_2 { get; set; }
        public string suburb_city { get; set; }
        public string state_province { get; set; }
        public string choose_state { get; set; }
        public string country { get; set; }
        public string choose_country { get; set; }
        public string zip_postcode { get; set; }
    }

    public class Returns
    {
        public string heading { get; set; }
        public string instructions { get; set; }
        public string error_no_qty { get; set; }
        public string none { get; set; }
        public string new_return { get; set; }
        public string from_order { get; set; }
        public string date_requested { get; set; }
        public string successful_heading { get; set; }
        public string successful { get; set; }
        public string _return { get; set; }
        public string last_update { get; set; }
        public string reason { get; set; }
        public string action { get; set; }
        public string comments { get; set; }
        public List1 list { get; set; }
        public Status status { get; set; }
    }

    public class List1
    {
        public string return_number { get; set; }
        public string product_details { get; set; }
    }

    public class Status
    {
        public string pending { get; set; }
        public string received { get; set; }
        public string authorized { get; set; }
        public string repaired { get; set; }
        public string refunded { get; set; }
        public string rejected { get; set; }
        public string cancelled { get; set; }
    }

    public class Settings
    {
        public string heading { get; set; }
        public string first_name { get; set; }
        public string last_name { get; set; }
        public string email { get; set; }
        public string company { get; set; }
        public string phone { get; set; }
        public string old_password { get; set; }
        public string new_password { get; set; }
        public string confirm_password { get; set; }
        public string update_details { get; set; }
    }

    public class Recent_Items
    {
        public string heading { get; set; }
        public string no_items { get; set; }
    }

    public class Wishlists
    {
        public string heading { get; set; }
        public string tag_line { get; set; }
        public string _new { get; set; }
        public string you_have_none { get; set; }
        public string empty_wishlist { get; set; }
        public string num_items { get; set; }
        public string add_item { get; set; }
        public string remove_item { get; set; }
        public string name { get; set; }
        public string shared { get; set; }
        public string action { get; set; }
        public string add { get; set; }
        public string delete_all { get; set; }
        public string edit { get; set; }
        public string view_heading { get; set; }
        public string share_intro { get; set; }
        public string num_products { get; set; }
        public string create { get; set; }
        public string save { get; set; }
        public string delete_alert { get; set; }
        public string create_new { get; set; }
        public string add_to_default { get; set; }
        public string enter_wishlist_name_error { get; set; }
    }

    public class Page
    {
        public string label { get; set; }
        public Rss rss { get; set; }
    }

    public class Rss
    {
        public string intro { get; set; }
        public string heading { get; set; }
        public Blog1 blog { get; set; }
        public Products products { get; set; }
        public Search search { get; set; }
    }

    public class Blog1
    {
        public string heading { get; set; }
        public string intro { get; set; }
        public string rss { get; set; }
        public string rss_atom { get; set; }
    }

    public class Products
    {
        public New _new { get; set; }
        public Popular popular { get; set; }
        public Featured featured { get; set; }
    }

    public class New
    {
        public string heading { get; set; }
        public string intro { get; set; }
        public string rss { get; set; }
        public string rss_atom { get; set; }
    }

    public class Popular
    {
        public string heading { get; set; }
        public string intro { get; set; }
        public string rss { get; set; }
        public string rss_atom { get; set; }
    }

    public class Featured
    {
        public string heading { get; set; }
        public string intro { get; set; }
        public string rss { get; set; }
        public string rss_atom { get; set; }
    }

    public class Search
    {
        public string heading { get; set; }
        public string intro1 { get; set; }
        public string intro2 { get; set; }
    }

    public class Forms
    {
        public string range { get; set; }
        public Contact_Us contact_us { get; set; }
        public Create_Account1 create_account { get; set; }
        public New_Password new_password { get; set; }
        public Address1 address { get; set; }
        public Payment_Methods1 payment_methods { get; set; }
        public Gift_Certificate1 gift_certificate { get; set; }
        public Inbox inbox { get; set; }
        public Search1 search { get; set; }
        public Wishlist wishlist { get; set; }
        public Validate validate { get; set; }
    }

    public class Contact_Us
    {
        public string full_name { get; set; }
        public string email { get; set; }
        public string company { get; set; }
        public string phone { get; set; }
        public string order { get; set; }
        public string rma { get; set; }
        public string question { get; set; }
        public string submit { get; set; }
        public string successful { get; set; }
    }

    public class Create_Account1
    {
        public string submit_value { get; set; }
    }

    public class New_Password
    {
        public string heading { get; set; }
        public string password { get; set; }
        public string password2 { get; set; }
        public string submit_value { get; set; }
    }

    public class Address1
    {
        public Add add { get; set; }
        public Edit edit { get; set; }
        public string confirm_delete { get; set; }
        public string submit_value { get; set; }
    }

    public class Add
    {
        public string heading { get; set; }
        public string description { get; set; }
    }

    public class Edit
    {
        public string heading { get; set; }
    }

    public class Payment_Methods1
    {
        public Add1 add { get; set; }
        public Edit1 edit { get; set; }
        public string confirm_delete { get; set; }
        public string submit_value { get; set; }
        public string first_name { get; set; }
        public string last_name { get; set; }
        public string company { get; set; }
        public string phone { get; set; }
        public string address1 { get; set; }
        public string address2 { get; set; }
        public string city { get; set; }
        public string country { get; set; }
        public string state { get; set; }
        public string postal_code { get; set; }
        public string choose_country { get; set; }
        public string default_instrument { get; set; }
    }

    public class Add1
    {
        public string heading { get; set; }
    }

    public class Edit1
    {
        public string heading { get; set; }
    }

    public class Gift_Certificate1
    {
        public Purchase1 purchase { get; set; }
        public Balance1 balance { get; set; }
    }

    public class Purchase1
    {
        public string to_name { get; set; }
        public string to_email { get; set; }
        public string from_name { get; set; }
        public string from_email { get; set; }
        public string message { get; set; }
        public string amount { get; set; }
        public string theme { get; set; }
        public string custom_range { get; set; }
        public string agree { get; set; }
        public string agree2 { get; set; }
        public string preview { get; set; }
        public string preview_error { get; set; }
        public string submit_value { get; set; }
    }

    public class Balance1
    {
        public string code { get; set; }
        public string submit_value { get; set; }
    }

    public class Inbox
    {
        public string order { get; set; }
        public string order_display { get; set; }
        public string subject { get; set; }
        public string message { get; set; }
        public string submit_value { get; set; }
        public string send_message { get; set; }
        public string clear_value { get; set; }
        public string no_orders { get; set; }
    }

    public class Search1
    {
        public string query { get; set; }
        public string show { get; set; }
        public string hide { get; set; }
        public string title { get; set; }
        public string price_range { get; set; }
        public string by_price { get; set; }
        public string by_setting { get; set; }
        public string search { get; set; }
        public Free_Shipping free_shipping { get; set; }
        public Featured_Products featured_products { get; set; }
        public string categories { get; set; }
        public string did_you_mean { get; set; }
        public string your_search_for { get; set; }
        public string no_match { get; set; }
        public Suggestions suggestions { get; set; }
        public string refine { get; set; }
        public string brand { get; set; }
        public string searchsubs { get; set; }
    }

    public class Free_Shipping
    {
        public string title { get; set; }
        public string free { get; set; }
        public string paid { get; set; }
    }

    public class Featured_Products
    {
        public string title { get; set; }
        public string enabled { get; set; }
        public string disabled { get; set; }
    }

    public class Suggestions
    {
        public string title { get; set; }
        public string line1 { get; set; }
        public string line2 { get; set; }
        public string line3 { get; set; }
    }

    public class Wishlist
    {
        public string name { get; set; }
        public string _public { get; set; }
    }

    public class Validate
    {
        public Account1 account { get; set; }
        public Common1 common { get; set; }
        public Contact contact { get; set; }
        public Gift gift { get; set; }
        public Payment_Method payment_method { get; set; }
        public Reviews reviews { get; set; }
    }

    public class Account1
    {
        public Edit2 edit { get; set; }
        public Reorder reorder { get; set; }
        public Inbox1 inbox { get; set; }
    }

    public class Edit2
    {
        public string password { get; set; }
        public string first_name { get; set; }
        public string last_name { get; set; }
        public string phone { get; set; }
    }

    public class Reorder
    {
        public string select_item { get; set; }
    }

    public class Inbox1
    {
        public string order { get; set; }
        public string subject { get; set; }
        public string message { get; set; }
    }

    public class Common1
    {
        public string name { get; set; }
        public string password { get; set; }
        public string password_match { get; set; }
        public string email_address { get; set; }
    }

    public class Contact
    {
        public string email_address { get; set; }
        public string question { get; set; }
    }

    public class Gift
    {
        public string to_name { get; set; }
        public string to_email { get; set; }
        public string from_name { get; set; }
        public string from_email { get; set; }
        public string cert_theme { get; set; }
        public string agree_terms { get; set; }
    }

    public class Payment_Method
    {
        public string credit_card_number { get; set; }
        public string expiration { get; set; }
        public string name_on_card { get; set; }
        public string cvv { get; set; }
    }

    public class Reviews
    {
        public string rating { get; set; }
        public string title { get; set; }
        public string comment { get; set; }
    }

    public class Products1
    {
        public string current_stock { get; set; }
        public string quantity { get; set; }
        public string change_product_options { get; set; }
        public string quantity_decrease { get; set; }
        public string quantity_increase { get; set; }
        public string quantity_error_message { get; set; }
        public string purchase_units { get; set; }
        public string max_purchase_quantity { get; set; }
        public string min_purchase_quantity { get; set; }
        public string related_products { get; set; }
        public string top { get; set; }
        public string similar_by_views { get; set; }
        public string featured { get; set; }
        public string file_option_set { get; set; }
        public string _new { get; set; }
        public string warranty { get; set; }
        public Reviews1 reviews { get; set; }
        public Videos videos { get; set; }
        public string add_to_cart { get; set; }
        public string adding_to_cart { get; set; }
        public string options { get; set; }
        public string none { get; set; }
        public string sku { get; set; }
        public string upc { get; set; }
        public string condition { get; set; }
        public string availability { get; set; }
        public string swatch_option_announcement { get; set; }
        public string shipping { get; set; }
        public string shipping_fixed { get; set; }
        public string shipping_free { get; set; }
        public string shipping_calculated { get; set; }
        public string sold_out { get; set; }
        public string pre_order { get; set; }
        public string choose_options { get; set; }
        public string quick_view { get; set; }
        public string compare { get; set; }
        public string max_filesize { get; set; }
        public string kilobytes_abbreviation { get; set; }
        public string filetypes { get; set; }
        public string choose_an_option { get; set; }
        public string select_one { get; set; }
        public string description { get; set; }
        public string price_with_tax { get; set; }
        public string price_without_tax { get; set; }
        public string including_tax { get; set; }
        public string excluding_tax { get; set; }
        public string weight { get; set; }
        public string width { get; set; }
        public string height { get; set; }
        public string depth { get; set; }
        public Measurement measurement { get; set; }
        public string you_save_opening_text { get; set; }
        public string you_save_closing_bracket { get; set; }
        public string gift_wrapping { get; set; }
        public string gift_wrapping_available { get; set; }
        public string quantity_min { get; set; }
        public string quantity_max { get; set; }
        public Bulk_Pricing bulk_pricing { get; set; }
        public string card_default_image_alt { get; set; }
    }

    public class Reviews1
    {
        public string hide { get; set; }
        public string _new { get; set; }
        public string show { get; set; }
        public string header { get; set; }
        public string link_to_review { get; set; }
        public string post_on_by { get; set; }
        public string rating_label { get; set; }
        public string select_rating { get; set; }
        public string anonymous_poster { get; set; }
        public string rating_aria_label { get; set; }
        public Rating rating { get; set; }
        public string write_a_review { get; set; }
        public string no_reviews { get; set; }
        public Form_Write form_write { get; set; }
    }

    public class Rating
    {
        public string _1 { get; set; }
        public string _2 { get; set; }
        public string _3 { get; set; }
        public string _4 { get; set; }
        public string _5 { get; set; }
    }

    public class Form_Write
    {
        public string name { get; set; }
        public string email { get; set; }
        public string subject { get; set; }
        public string comments { get; set; }
        public string submit_value { get; set; }
    }

    public class Videos
    {
        public string header { get; set; }
        public string hide { get; set; }
        public string show { get; set; }
    }

    public class Measurement
    {
        public string metric { get; set; }
        public string imperial { get; set; }
    }

    public class Bulk_Pricing
    {
        public string title { get; set; }
        public string view { get; set; }
        public string modal_title { get; set; }
        public string instructions { get; set; }
        public string range { get; set; }
        public string percent { get; set; }
        public string price { get; set; }
        public string _fixed { get; set; }
    }

    public class Invoice
    {
        public string for_order { get; set; }
        public string phone { get; set; }
        public string email { get; set; }
        public string order { get; set; }
        public string payment_method { get; set; }
        public string order_date { get; set; }
        public string shipping_method { get; set; }
        public string order_items { get; set; }
        public string qty { get; set; }
        public string code { get; set; }
        public string shipping_address { get; set; }
        public string product_name { get; set; }
        public string price { get; set; }
        public string total { get; set; }
        public string comments { get; set; }
    }

    public class Newsletter
    {
        public string subscribe { get; set; }
        public string subscribe_intro { get; set; }
        public string subscribe_submit { get; set; }
        public string email_placeholder { get; set; }
        public string subscribed_heading { get; set; }
        public string subscribed_heading_error { get; set; }
        public string subscribed_message { get; set; }
        public string unsubscribed_heading { get; set; }
        public string unsubscribed_message { get; set; }
    }

    public class Social
    {
        public string connect { get; set; }
    }

    public class Errors
    {
        public string shipping_quote_failure { get; set; }
        public string state_error { get; set; }
    }

    public class Search2
    {
        public string errorMessage { get; set; }
        public Quick_Search quick_search { get; set; }
        public Results results { get; set; }
        public Faceted faceted { get; set; }
        public Error error { get; set; }
        public string tabs_accesibility_hint { get; set; }
    }

    public class Quick_Search
    {
        public string input_label { get; set; }
        public string input_placeholder { get; set; }
    }

    public class Results
    {
        public string form_label { get; set; }
        public string form_button_text { get; set; }
        public string count { get; set; }
        public string quick_count { get; set; }
        public string quick_count_live { get; set; }
        public string product_count { get; set; }
        public string content_count { get; set; }
    }

    public class Faceted
    {
        public Selected selected { get; set; }
        public Range range { get; set; }
        public Rating1 rating { get; set; }
        public string toggleSection { get; set; }
        public string clear { get; set; }
        public string more { get; set; }
        public string showmore { get; set; }
        public string showless { get; set; }
        public string showfilters { get; set; }
        public string hidefilters { get; set; }
        public string browseby { get; set; }
    }

    public class Selected
    {
        public string title { get; set; }
        public string ratinglabel { get; set; }
        public string nofilters { get; set; }
        public string clearall { get; set; }
    }

    public class Range
    {
        public string update { get; set; }
        public string minplaceholder { get; set; }
        public string maxplaceholder { get; set; }
    }

    public class Rating1
    {
        public string andup { get; set; }
    }

    public class Error
    {
        public string empty_field { get; set; }
    }

    public class Page_Not_Found
    {
        public string page_heading { get; set; }
        public string message { get; set; }
    }

    public class Server_Error
    {
        public string page_heading { get; set; }
        public string message { get; set; }
    }

    public class Forbidden
    {
        public string page_heading { get; set; }
        public string if_you_were_signed_in { get; set; }
        public string sign_in { get; set; }
        public string to_continue { get; set; }
    }

    public class Sitemap
    {
        public string page_title { get; set; }
        public string show_all_link { get; set; }
    }

    public class Text_Truncate
    {
        public string view_more { get; set; }
        public string view_less { get; set; }
    }

    public class Maintenance
    {
        public string down { get; set; }
    }

    public class Carousel
    {
        public string arrow_and_dot_aria_label { get; set; }
        public string active_dot_aria_label { get; set; }
        public string content_announce_message { get; set; }
        public string play_pause_button_play { get; set; }
        public string play_pause_button_pause { get; set; }
        public string play_pause_button_aria_play { get; set; }
        public string play_pause_button_aria_pause { get; set; }
        public string slide_number { get; set; }
    }

    public class Validation_Messages
    {
        public string valid_email { get; set; }
        public string password { get; set; }
        public string password_match { get; set; }
        public string invalid_password { get; set; }
        public string field_not_blank { get; set; }
        public string certificate_amount { get; set; }
        public string certificate_amount_range { get; set; }
        public string price_min_evaluation { get; set; }
        public string price_max_evaluation { get; set; }
        public string price_min_not_entered { get; set; }
        public string price_max_not_entered { get; set; }
        public string price_invalid_value { get; set; }
        public string invalid_gift_certificate { get; set; }
    }

    public class Validation_Fallback_Messages
    {
        public string valid_email { get; set; }
        public string password { get; set; }
        public string password_match { get; set; }
        public string invalid_password { get; set; }
        public string field_not_blank { get; set; }
        public string certificate_amount { get; set; }
        public string certificate_amount_range { get; set; }
        public string price_min_evaluation { get; set; }
        public string price_max_evaluation { get; set; }
        public string price_min_not_entered { get; set; }
        public string price_max_not_entered { get; set; }
        public string price_invalid_value { get; set; }
        public string invalid_gift_certificate { get; set; }
    }

    public class Validation_Default_Messages
    {
        public string valid_email { get; set; }
        public string password { get; set; }
        public string password_match { get; set; }
        public string invalid_password { get; set; }
        public string field_not_blank { get; set; }
        public string certificate_amount { get; set; }
        public string certificate_amount_range { get; set; }
        public string price_min_evaluation { get; set; }
        public string price_max_evaluation { get; set; }
        public string price_min_not_entered { get; set; }
        public string price_max_not_entered { get; set; }
        public string price_invalid_value { get; set; }
        public string invalid_gift_certificate { get; set; }
    }

    public class Page_Builder
    {
        public string pdp_sale_badge_label { get; set; }
        public string pdp_sold_out_label { get; set; }
        public string pdpsalepricelabel { get; set; }
        public string pdpnonsalepricelabel { get; set; }
        public string pdpretailpricelabel { get; set; }
        public string pdpcustomfieldstablabel { get; set; }
    }

    public class Consent_Manager
    {
        public string data_collection_warning { get; set; }
        public string accept_all_cookies { get; set; }
        public string gdpr_settings { get; set; }
        public string data_collection_preferences { get; set; }
        public string manage_data_collection_preferences { get; set; }
        public string use_data_by_cookies { get; set; }
        public string data_categories_table { get; set; }
        public string allow { get; set; }
        public string accept { get; set; }
        public string deny { get; set; }
        public string dismiss { get; set; }
        public string reject_all { get; set; }
        public string category { get; set; }
        public string purpose { get; set; }
        public string functional_category { get; set; }
        public string functional_purpose { get; set; }
        public string analytics_category { get; set; }
        public string analytics_purpose { get; set; }
        public string targeting_category { get; set; }
        public string advertising_category { get; set; }
        public string advertising_purpose { get; set; }
        public string essential_category { get; set; }
        public string esential_purpose { get; set; }
        public string yes { get; set; }
        public string no { get; set; }
        public string not_available { get; set; }
        public string cancel { get; set; }
        public string save { get; set; }
        public string back_to_preferences { get; set; }
        public string close_without_changes { get; set; }
        public string unsaved_changes { get; set; }
        public string by_using { get; set; }
        public string agree_on_data_collection { get; set; }
        public string change_preferences { get; set; }
        public string cancel_dialog_title { get; set; }
        public string privacy_policy { get; set; }
        public string allow_category_tracking { get; set; }
        public string disallow_category_tracking { get; set; }
    }

}