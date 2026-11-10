var category;
var productGridGlobal;
var CustomFilds = [];
var AllCollorsFiltres = [];
var productsListAll = [];
var FiltredProductsListAll = [];
var countIndex = 12;
var priceMin = -1;
var priceMax = -1;
var isFiltredProducts = false;

var FiltrsWithFilterImets = [];

var ProductsWithFiltres = [];
var CrossProducts = [];
var SortingList = [];

var CurrentFilters = [];
var TempCurrentFilters = [];
var CurentFilterName = "";
var CurentPageIndex = 1;
var ItemsViewDefaultCount = 15;
var CurentFilterTypeId = 0;
var isRangeClick = false;

var UrlAction = {
    Add: 1,
    Update: 2,
    Delete: 3
}

class SortingItem {
    constructor(name, title) {
        this.Name = name;
        this.Title = title;
    }
}

class FilterColor {

    constructor(products, colorName, count, isChecked) {
        this.ProductInventoryListAll = products;
        this.ColorName = colorName;
        this.Count = count;
        this.IsChecked = isChecked;
    }
}

class FilterList {

    constructor(colors, styles, prices, isChecked) {
        this.Colors = colors;
        this.Styles = styles;
        this.Prices = prices;
    }
}

class Filters {

    constructor(name, filterItems) {
        this.Name = name;
        this.FilterItems = filterItems;
    }
}

class Filter {

    constructor(name, fields) {
        this.Name = name;
        this.Fields = fields;
    }
}

class CustomFieldFirst {
    constructor(customFieldName, castomFields, itemsViewCount) {
        this.CustomFieldName = customFieldName;
        this.CastomFields = castomFields;
        this.ItemsViewCount = itemsViewCount;
        this.IsColopsate = true;
    }
}

class CastomFildBigComerceApi {

    constructor(name, count, productIds, productInventoryListAll, isChecked) {
        this.Name = name;
        this.Count = count;
        this.ProductIds = productIds;
        this.ProductInventoryListAll = productInventoryListAll;
        this.IsChecked = isChecked;
    }
}


window.addEventListener('error', (e) => {
     sendError(e);           
 });


window.addEventListener('unhandledrejection', (e) => { 
     sendError(e);
});



function sendError(e){
	console.log(e);

	if(e.filename !== undefined && e.filename.indexOf("filterOrangeApp") > 0){


    $.ajax({
        url: "https://bigapp.orange5.com/Home/LogFiltersError",
        type: "POST",
        dataType: "json",
        contentType: "application/json; charset=utf-8",
        data: JSON.stringify({ url: e.filename, message: e.message, lineno: e.lineno }),
        success: function (result) {
            // when call is sucessfull
        },
        error: function (err) {
            // check the err for error details
        }
    });
}
}



 //  setTimeout(() => { throw 'Hello world'; }, 1000);



/// main

 var urlScript = "";
 var base_url = "";
 var pageAll = "";
	

function preloadFunc() {

 pageAllDiv = $(".page").html();

  base_url = window.location.origin.replace("https://", "");
   // base_url = base_url.replace(".com", "");

    var location = window.location.href.slice(0, -1);

 if (/Android|webOS|iPhone|iPad|iPod|BlackBerry|BB|PlayBook|IEMobile|Windows Phone|Kindle|Silk|Opera Mini/i
        .test(navigator.userAgent)) {
        isMobile = true;
        // alert("?? ??????????? ????????? ?????????? (??????? ??? ???????).")
       $(".search-icon.submit").css("margin-top","25px");

    } //else alert("?? ??????????? ??.")

if(window.location.href.indexOf("ignore=true") > 0 /* || window.location.origin == "https://shop.therainbowserpent.org/"*/)
{
     return;
}


if(window.location.href == "https://shop.therainbowserpent.org/")
{
	return;
}


   var panelPanelLarge = `#search-results-heading {
  			display: none;  
		}`;

    var stylePanelPanelLarge = document.createElement("style");
    stylePanelPanelLarge.innerText = panelPanelLarge;
    document.head.appendChild(stylePanelPanelLarge);

    var navBar = `.navBar {
  			display: none;  
		}`;

    var styleNavBar = document.createElement("style");
    stylePanelPanelLarge.innerText = navBar;
    document.head.appendChild(styleNavBar);


    var pruduct = `.productGrid .product {
  		display: none;  
	}`;
    var pagination = `.pagination-list {
  		display: none;  
	}`;

    var styleruduct = document.createElement("style");
    styleruduct.innerText = pruduct;
    document.head.appendChild(styleruduct);

    var stylepPagination = document.createElement("style");
    stylepPagination.innerText = pagination;
    document.head.appendChild(stylepPagination);

    var shopByPrice = `.sidebarBlock {
  		display: none;  
	}`;

    var stylepShopByPrice = document.createElement("style");
    stylepShopByPrice.innerText = shopByPrice;
    document.head.appendChild(stylepShopByPrice);

    var actionBar = `.actionBar {
  		display: none;  
	}`;

    var stylepActionBar = document.createElement("style");
    stylepActionBar.innerText = actionBar;
    document.head.appendChild(stylepActionBar);

    var pageSidebar = `.page-sidebar {
  		display: none;  
	}`;

    var stylepPageSidebar = document.createElement("style");
    stylepPageSidebar.innerText = pageSidebar;
    document.head.appendChild(stylepPageSidebar);
/*

var pageAll = `.page{
  		display: none;  opacity: 0;
	}`;

    var stylepPageAll = document.createElement("style");
    stylepPageAll .innerText = pageAll;
    document.head.appendChild(stylepPageAll );
*/



 $.ajax({
  type: "POST",
  url: "https://" + base_url + "/content/OrangeFilters/Category/settings.json", 

}).done(function( settings ) {
   
    Settings = settings;
   curentSorting = Settings.SortingValue;

   if(!settings.On){
	returtHiddenTegs();
    	return;
    }

 });
}

function preloadFunc2() {


  base_url = window.location.origin.replace("https://", "");
  //  base_url = base_url.replace(".com", "");

   $.ajax({
  type: "POST",
  url: "https://" + base_url + "/content/OrangeFilters/Category/settings.json", 

}).done(function( settings ) {
   
    Settings = settings;
   curentSorting = Settings.SortingValue;

  /* if(!settings.On){
    	return;
    }
*/

    var location = window.location.href.slice(0, -1);



/*
if(window.location.href.indexOf("ignore=true") > 0)
{
     return;
}*/

  /*  var panelPanelLarge = `#search-results-heading {
  			display: none;  
		}`;

    var stylePanelPanelLarge = document.createElement("style");
    stylePanelPanelLarge.innerText = panelPanelLarge;
    document.head.appendChild(stylePanelPanelLarge);

    var navBar = `.navBar {
  			display: none;  
		}`;

    var styleNavBar = document.createElement("style");
    stylePanelPanelLarge.innerText = navBar;
    document.head.appendChild(styleNavBar);


    var pruduct = `.productGrid .product {
  		display: none;  
	}`;
    var pagination = `.pagination-list {
  		display: none;  
	}`;

    var styleruduct = document.createElement("style");
    styleruduct.innerText = pruduct;
    document.head.appendChild(styleruduct);

    var stylepPagination = document.createElement("style");
    stylepPagination.innerText = pagination;
    document.head.appendChild(stylepPagination);

    var shopByPrice = `.sidebarBlock {
  		display: none;  
	}`;

    var stylepShopByPrice = document.createElement("style");
    stylepShopByPrice.innerText = shopByPrice;
    document.head.appendChild(stylepShopByPrice);

    var actionBar = `.actionBar {
  		display: none;  
	}`;

    var stylepActionBar = document.createElement("style");
    stylepActionBar.innerText = actionBar;
    document.head.appendChild(stylepActionBar);

    var pageSidebar = `.page-sidebar {
  		display: none;  
	}`;

    var stylepPageSidebar = document.createElement("style");
    stylepPageSidebar.innerText = pageSidebar;
    document.head.appendChild(stylepPageSidebar);*/

 var pageAll = `.page {
  		display: none;  
	}`;

    var stylepPageAll = document.createElement("style");
    stylepPageAll .innerText = pageAll;
    document.head.appendChild(stylepPageAll );


});
}

window.onpaint = preloadFunc();


$(document).ready(function () {

var filename = "/affirm.js";

// urlScript = removeJS(filename);


    onLoadFunctions();

    $(".modal-close").on("click", function () {
        // alert("d");
        $('.modal-login').removeClass('open');
        setTimeout(function () {
            $(".modal-login").css('display', 'none');
        }, 50)
    });
 
       $("a.addItemToList").on("click", modalFilterClick);
       $("a.quickSearch-mobileToggle").on("click", hideMobileSearch);

if(isMobile){
  
}

});

function hideMobileSearch(event)
{
	event.preventDefault();
	$("#quickSearch").hide();
}


var page = "";
var pageSidebar2 = "";
var pagination3 = "";
var actionBar2 = "";
var isMobile = false;
var idSidebar = "aside.page-sidebar";
var containerHTML = ""

function onLoadFunctions() {

        
    if (/Android|webOS|iPhone|iPad|iPod|BlackBerry|BB|PlayBook|IEMobile|Windows Phone|Kindle|Silk|Opera Mini/i
        .test(navigator.userAgent)) {
        isMobile = true;
        // alert("?? ??????????? ????????? ?????????? (??????? ??? ???????).")
       $(".search-icon.submit").css("margin-top","25px");

    } //else alert("?? ??????????? ??.")

if(window.location.href.indexOf("ignore=true") > 0 /* || window.location.origin == "https://shop.therainbowserpent.org/"*/)
{
     return;
}


if(window.location.href == "https://shop.therainbowserpent.org/")
{
	return;
}



   $.ajax({
  type: "POST",
  url: "https://" + base_url + "/content/OrangeFilters/Category/settings.json", 

}).done(function( settings ) {
   
    Settings = settings;
   curentSorting = Settings.SortingValue;

   if(!settings.On){
    	return;
    }


 var cssFileName = window.location.origin + "/content/OrangeFilters/css/filterApp2.css";


 var element = document.createElement("link");
    element.setAttribute("rel", "stylesheet");
	element.setAttribute("type", "text/css");
	element.setAttribute("href", cssFileName );
	document.getElementsByTagName("head")[0].appendChild(element);


    var location = window.location.href.slice(0, -1);



    var location = window.location.href.slice(0, -1);

    if (location.indexOf("orange5") < 0 && location.indexOf("jaxcofurniture") < 0) {

        setProductCountSrt(FiltredProductsListAll.length);
        $("#search-results-heading").empty();
    }

    EpmtySidebarBlock();
    pagination3 = $(".pagination-list").html();

    actionBar2 = $(".actionBar").html();
    containerHTML = $(".container").html();



    page = $(".page").html();
    pageSidebar2 = $(idSidebar).html();
   
    //  addSpiner();
    $('.spinner').css('display', 'block');
    var productGrid = $(".productGrid").html();
    // $(".productGrid").empty();
    //  alert(productGrid);

    var location = window.location.href.slice(0, -1);
    if (location == "https://orange5.mybigcommerce.com") {
        return;
    }

    var productGrid = $(".productGrid").html();
    var navList = $(".navList").html();

    if (typeof productGrid != "undefined" || typeof navList != "undefined") {
        $(document.body).addClass('body_loading');

        addSpiner2();

        if (typeof productGrid == "undefined") {
            $(".page-content").append("<ul class='productGrid'></ul>");
            $(".page-content").append("<nav class='pagination' aria-label='pagination'><ul class='pagination-list></ul></nav>");
        }
    }
    else {
        return;
    }

    if(!isMobile)
	{
    		addSorting();
	}
    var onlyUrl = window.location.href.replace(window.location.search, '');

    var url = onlyUrl.replace(window.location.origin, "");



    var pageSidebar = $(idSidebar).html();

    if (typeof pageSidebar == "undefined") {
        addSideBarQuery();
       if(!isMobile)
	{
    		addSorting();
	}
        //$(idSidebar).append("<div style=\"height:20px;\"><div id='clearDiv'></br><a style=\"color: #6293d6; font-size:20px; \" onclick=\" LoadStart()\" name=\"\">Clear</a></div></div>");

        $(idSidebar).append("<div></br></div>");
    }
$("#clearDiv").hide();

 $(idSidebar).append("<div style=\"height:20px;\"><div id='clearDiv'></br><a style=\"color: #6293d6; font-size:20px; \" onclick=\" LoadStart()\" name=\"\">Clear</a></div></div>");
    $(idSidebar).append("<div id='filterDiv' style=\"margin-top:-15px;\"></div>");
    $(idSidebar).append("<div></br></div>");
//$(idSidebar).attr("style", "width: 25%!important;");

    if (location.indexOf("search_query") > 0 || location.indexOf("search_query_adv") > 0) {

        var address = window.location.search;
        const urlParams = new URLSearchParams(address);
        var search_query = urlParams.get('search_query');

        if (search_query == null) {
            search_query = urlParams.get('search_query_adv');
        }
        //  alert(search_query);
        GetProducts(search_query, productGrid, curentSorting);
    }
    else {
        GetProducts(url, productGrid, curentSorting);
    }

    addModal(idSidebar);

 //   if (isMobile)

    $(idSidebar).append("<div class=\"range\" style=\"margin-bottom:45px;\"></div>");
  /*  addPrice("price", 40, 6470, "$");
    addPrice("width", 30, 500, "");
    addPrice("height", 10, 100, "");
    addPrice("depth", 30, 590, "");
    addPrice("weight", 4, 667, "");*/
   $(".search-icon.submit").css("margin-top","25px");
});
}

function addSpiner2() {

    var spiner = "<div class=\"full_loader_img\">" +
        "<img style=\"width:50px;\" src=\"https://" + base_url + "/content/OrangeFilters/img/hourglass3.svg\" >" +
        "</div>" +
        "<div class=\"ajax-loader\" style=\"\">" +
        "<div class=\"ajax-loader-circle\">" +
        "<svg class=\"ajax-loader-circle-svg\" viewBox=\"0 0 500 500\">" +
        "<circle cx=\"250\" cy=\"250\" r=\"233\"></circle>" +
        "</svg></div></div>";

    const template = document.createElement('div');

    template.innerHTML = spiner;
    template.className = "loader_c";
    document.body.appendChild(template);
}

//window.onload = onLoadFunctions;

function addModal(id) {

    var html = "<div class=\"modal-login\"> <div class=\"modal-box\">  <div class=\"modal-body\">" +
        "<div style=\"display:flex; justify-content:flex-end; width:20px; height:20px; padding:0;\">" +
        "<img class=\"modal-close\" onclick=\"CloseModal()\" style=\"width:20px; height:20px;\" src=\"https://" + base_url + "/content/OrangeFilters/img/close_icon.png\"></div>" +
        "<div class=\"\">" +
        " <div style=\"max-height: 624.3px; margin-top:0px;\">" +
        "<div id=\"modalName\"></div>" +
        "<input class=\"form-input\" id=\"modalSerch\" type=\"search\" placeholder=\"Search\" onkeyup=\"searchFilter(this)\">" +
        "<br /> <ul class=\"navList facetedSearch-optionColumns\" style=\"padding-left:20px;\" id=\"modalUL\"></ul></div></div>" +
        "<div style=\"padding:1px;\">" +
        "<label style=\"display:inline-block;\"></label>" +
        "</div></div> </div>  </div>";
   // $(id).append("<div id='filterDiv'></div>");

    const template = document.createElement('div');
    template.innerHTML = html;

    document.body.appendChild(template);

    console.log("alesr");
}

function CloseModal() {

    $('.modal-login').removeClass('open');
    setTimeout(function () {
        $(".modal-login").css('display', 'none');
    }, 50)
}

function filterAll(checkBoxFilter) {


    if (getAllSelectedCheckBoxes().length > 0) {
        $("#clearDiv").show();
        $(".subcategory-item").hide();
	$(".page-content").find(".navList").hide();
    }
    else {
        $("#clearDiv").hide();
        $(".subcategory-item").show();
	$(".page-content").find(".navList").show();
    }

    var index = getPageIndexFromUrl();

    if (checkBoxFilter != '' && checkBoxFilter.className != undefined ) {
        if (checkBoxFilter.className == "button_price1") {
            if (!rangeGo(checkBoxFilter.name)) return;
            $("#clearDiv").show();
        }
        else {

            if (checkBoxFilter.checked) {
                const action = UrlAction.Add;

                AddParametrToUrl(checkBoxFilter.className, checkBoxFilter.name, action);
            }
            else {
                const action = UrlAction.Delete;

                AddParametrToUrl(checkBoxFilter.className, checkBoxFilter.name, action);
            }
        }

        index = 1;
    }

    FiltredProductsListAll = getRange(productsListAll);
    var selectedAllListNames = getAllSelectedCheckBoxes();

    var curentFilterName = checkBoxFilter.className;

    if (selectedAllListNames.length == 1) {
        curentFilterName = selectedAllListNames[0].Name;
        $("#clearDiv").show();
    }

    if (FiltredProductsListAll.length != productsListAll.length) { $("#clearDiv").show(); }

    if (selectedAllListNames.length == 0) {
        generateCheckBoxFiltresByRange(FiltredProductsListAll);
        // if (checkBoxFilter.className != "button_price1") { $("#clearDiv").hide(); }
    }
    else if (selectedAllListNames.length > 0 && checkBoxFilter.className == "button_price1" || checkBoxFilter == '') {
        $("#clearDiv").show();
        generateCheckBoxFiltresByRange(FiltredProductsListAll);
        if (curentFilterName == checkBoxFilter.className) {
            setcurenFilter(curentFilterName);
            getCheckBoxesAndSenCurentFilters(curentFilterName, true);
        }
        else {

            getCheckBoxesAndSenCurentFilters(curentFilterName, false);
        }

        checkBoxFiltration(curentFilterName);

        FiltredProductsListAll = [];
        CurrentFilters.forEach(function (filter) {
            if (curentFilterName == filter.CustomFieldName || curentFilterName == "button_price1" || checkBoxFilter == '') {
                filter.CastomFields.forEach(function (curentFilter) {
                    if (curentFilter.IsChecked) {
                        curentFilter.ProductInventoryListAll.forEach(function (product) {

                            var filter = FiltredProductsListAll.filter(c => c.ID == product.ID);
                            if (filter.length == 0) {
                                FiltredProductsListAll.push(product);
                            }
                        });
                    }
                });
            }
        });
        if (FiltredProductsListAll.length > 0) {
            FiltredProductsListAll = getRange(FiltredProductsListAll);
        }
    }
    else {

        if (curentFilterName == checkBoxFilter.className) {
            setcurenFilter(curentFilterName);
            getCheckBoxesAndSenCurentFilters(curentFilterName, true);
        }
        else {

            getCheckBoxesAndSenCurentFilters(curentFilterName, false);
        }

        checkBoxFiltration(curentFilterName);

        FiltredProductsListAll = [];
        CurrentFilters.forEach(function (filter) {
            //   if (curentFilterName == filter.CustomFieldName) {
            filter.CastomFields.forEach(function (curentFilter) {
                if (curentFilter.IsChecked) {
                    curentFilter.ProductInventoryListAll.forEach(function (product) {
			if(product != undefined && product.ID != undefined){
                        	var filter = FiltredProductsListAll.filter(c => c.ID == product.ID);
                        		if (filter.length == 0) {
                            		FiltredProductsListAll.push(product);
                        	}
			}
                    });
                }
            });
            //  }
        });

        FiltredProductsListAll = getRange(FiltredProductsListAll);
    }

    addFilterList(false);
    sortFunc(curentSorting);
    setProductCountSrt(FiltredProductsListAll.length);
    if (FiltredProductsListAll.length > 0) {
        let listPaging = GetProductByPage(1, GetProducts2());
        itemsList = "";
        listPaging.forEach(function (product) {
            itemsList += getProductHtmlElemrnt(product);
        });
	 fillProductGrid(listPaging);

        pagination(FiltredProductsListAll, index);

     //   $(".productGrid").empty();
      //  $(".productGrid").append(itemsList);
    }
    else {
        $(".productGrid").empty();
        $(".pagination").empty();
        $(".pagination-item pagination-item--next").empty();
    }

    addPriceInformationsOrange();

    reloadAffirm();
}

function reloadAffirm() {
    var filename = "/affirm.js";
    urlScript = removeJS(filename);

    if (urlScript != "") {
        var s = document.createElement("script");
        s.type = "text/javascript";
        s.src = urlScript;
        $("head").append(s);
    }

  
   $("a.addItemToList").on("click", modalFilterClick);
}

function removeJS(filename) {
    var tags = document.getElementsByTagName('script');


    for (var i = tags.length; i >= 0; i--) { //search backwards within nodelist for matching elements to remove
        if (tags[i] && tags[i].getAttribute('src') != null && tags[i].getAttribute('src').indexOf(filename) != -1) {

            var urlScript = tags[i].getAttribute('src');
            tags[i].parentNode.removeChild(tags[i]); //remove element by calling parentNode.removeChild()
            return urlScript;
        }
    }

    return "";
}

var curentSelectedFilter;
function setcurenFilter(curenFilterName) {

    var filter = CurrentFilters.filter(c => c.CustomFieldName == curenFilterName);

    if (filter.length > 0) {
        curentSelectedFilter = new CustomFieldFirst(curenFilterName, [], ItemsViewDefaultCount);

        filter[0].CastomFields.forEach(function (field) {
            const isSelecdetFilterItem = checkIfCheckedFilter(curenFilterName, field.Name);
            var curentfilter = new CastomFildBigComerceApi(field.Name, field.Count, field.ProductIds, field.ProductInventoryListAll, isSelecdetFilterItem);
            curentSelectedFilter.CastomFields.push(curentfilter);
        });
    }
}

function setSelectedFilter(filterName) {

    var filter = FiltrsWithFilterImets.filter(c => c.CustomFieldName == filterName);
    var castomFields = [];

    filter[0].CastomFields.forEach(function (filterItem) {
        const isSelecdetFilterItem = checkIfCheckedFilter(filterName, filterItem.Name);
        var curentfilter = new CastomFildBigComerceApi(filterItem.Name, filterItem.Count, filterItem.ProductIds, filterItem.ProductInventoryListAll, isSelecdetFilterItem);
        castomFields.push(curentfilter);
    });

    return castomFields;

}

function generateCheckBoxFiltresByRange(products) {

    CurrentFilters = [];
    FiltrsWithFilterImets = [];
    products.forEach(function (product) {
        try {
            product.CustomField.forEach(function (field) {
                if (field.Name != "Dimensions" && field.Name != "Weight" && field.Name != "Dimesnions") {

                    var filter = CurrentFilters.filter(c => c.CustomFieldName == field.Name);

                    if (filter.length == 0) {

                        var customField = new CustomFieldFirst(field.Name, [], ItemsViewDefaultCount);
                        const isSelecdetFilterItem = checkIfCheckedFilter(field.Name, field.Value);
                        var filterItem = createfilterItem(field.Value, product, isSelecdetFilterItem);
                        customField.CastomFields.push(filterItem);
                        FiltrsWithFilterImets.push(customField);
                        CurrentFilters.push(customField);
                    }
                    else {
                        var filterItem = filter[0].CastomFields.filter(c => c.Name == field.Value);
                        if (filterItem.length == 0) {

                            const isSelecdetFilterItem = checkIfCheckedFilter(field.Name, field.Value);
                            var filterItemNew = createfilterItem(field.Value, product, isSelecdetFilterItem);
                            filter[0].CastomFields.push(filterItemNew);
                        }
                        else {
                            var productNew = filterItem[0].ProductInventoryListAll.filter(c => c.ID == product.ID);
                            if (productNew.length == 0) {
                                filterItem[0].ProductIds.push(product.ID);
                                filterItem[0].ProductInventoryListAll.push(product);
                            }
                        }
                    }

                }
            });
        }
        catch (error) {
            const e = error;
        }
    });
}

function checkBoxFiltration(curentFilterName) {

    //  var selectedListNames = getSelectedCheckBoxesByName(curentFilterName);
    var selectedAllListNames = getAllSelectedCheckBoxes();

    var products = [];

    FiltrsWithFilterImets.forEach(function (filter) {
        if (filter.CustomFieldName != curentFilterName) {
            try {
                var removeList = [];
                filter.CastomFields.forEach(function (filterItem) {

                    filterItem.ProductInventoryListAll.forEach(function (product) {

                        try {
                            var countSelecteFilters = 0;
                            selectedAllListNames.forEach(function (filterList) {

                                var isItem = false;
                                filterList.FilterItems.forEach(function (name) {
                                    var customFilds = product.CustomField.filter(c => c.Name == filterList.Name && c.Value == name);
                                    if (customFilds.length > 0) {
                                        isItem = true
                                    }
                                });

                                if (isItem) { countSelecteFilters++; }
                            });

                            if (countSelecteFilters != selectedAllListNames.length) {
                                removeFilterItems(product.ID, filter.CustomFieldName, filterItem.Name)
                            }
                            else {
                                products.push(product);
                               // console.log(product);
                            }
                        }
                        catch (err) {
                            var g = 0;
                        }
                    });
                });
            }
            catch (err) {
                var t = err;
            }
        }
    });
}

function removeFilterItems(productId, filterName, filterItemName) {

    var filter = CurrentFilters.filter(c => c.CustomFieldName == filterName);

    if (filter.length > 0) {
        try {
            var custonFielsd = filter[0].CastomFields.filter(c => c.Name == filterItemName);

            if (custonFielsd.length > 0) {
                custonFielsd[0].ProductInventoryListAll = custonFielsd[0].ProductInventoryListAll.filter(item => item.ID !== productId);
                custonFielsd[0].ProductIds = custonFielsd[0].ProductIds.filter(item => item.ID !== productId);
            }
        }
        catch (err) {
            var f = err;
        }
    }

}

function getCheckBoxesAndSenCurentFilters(cutentFilter, isChangeCurent) {

    CurrentFilters = [];
    FiltrsWithFilterImets.forEach(function (filter) {

        if (filter.CustomFieldName != "Dimensions" && filter.CustomFieldName != "Weight" && filter.CustomFieldName != "Dimesnions") {

            var curentCustomField = new CustomFieldFirst(filter.CustomFieldName, [], ItemsViewDefaultCount);
            if (cutentFilter != filter.CustomFieldName) {

                filter.CastomFields.forEach(function (field) {
                    const isSelecdetFilterItem = checkIfCheckedFilter(filter.CustomFieldName, field.Name);
                    var curentfilter = new CastomFildBigComerceApi(field.Name, field.Count, field.ProductIds, field.ProductInventoryListAll, isSelecdetFilterItem);
                    curentCustomField.CastomFields.push(curentfilter);
                });

                CurrentFilters.push(curentCustomField);
            }
            else if (isChangeCurent) {

                CurrentFilters.push(curentSelectedFilter);
            }
            else {
                curentCustomField.CastomFields = setSelectedFilter(cutentFilter);
                CurrentFilters.push(curentCustomField);
            }
        }
    });
}

function checkIfCheckedFilter(filterName, itemName) {
    var checkboxes = document.getElementsByClassName(filterName);
    for (var checkbox of checkboxes) {
        if (checkbox.checked && itemName == checkbox.name) {
            return true;
        }
    }

    return false;
}

function getSelectedCheckBoxesByName(filterName) {

    var selectedList = [];
    var checkboxes = document.getElementsByClassName(filterName);

    for (var checkbox of checkboxes) {
        if (checkbox.checked) {
            selectedList.push(checkbox.name);
        }
    }

    return selectedList;
}


function getAllSelectedCheckBoxes() {

    var selectedFillterList = [];

    FiltrsWithFilterImets.forEach(function (filter) {
        var list = getSelectedCheckBoxesByName(filter.CustomFieldName);
        if (list.length > 0) {
            var filterItem = new Filters(filter.CustomFieldName, list);
            selectedFillterList.push(filterItem);
        }

    });

    return selectedFillterList;
}

function createfilterItem(name, product, isSelecdetFilterItem) {
    var ProductIds = [];
    var ProductInventoryListAll = [];

    ProductIds.push(product.ID);
    ProductInventoryListAll.push(product);

    return new CastomFildBigComerceApi(name, 0, ProductIds, ProductInventoryListAll, isSelecdetFilterItem);
}

function StartFill(clearAll) {
    FiltrsWithFilterImets = [];
    CurrentFilters = [];
    TempFilters = [];

    CustomFilds.forEach(function (filter) {

        if (filter.CustomFieldName != "Dimensions" && filter.CustomFieldName != "Weight" && filter.CustomFieldName != "Dimesnions") {
            var checkboxes = document.getElementsByClassName(filter.CustomFieldName);
            for (var checkbox of checkboxes) {
                checkbox.checked = false;
            }

            var customField = new CustomFieldFirst(filter.CustomFieldName, [], ItemsViewDefaultCount);
            var curentCustomField = new CustomFieldFirst(filter.CustomFieldName, [], ItemsViewDefaultCount);
            var tempCustomField = new CustomFieldFirst(filter.CustomFieldName, [], ItemsViewDefaultCount);

            filter.CastomFields.forEach(function (field) {

                //    field.ProductInventoryListAll = [];

                /*  for (var i = 0; i < field.ProductIds.length; i++) {
                      field.ProductInventoryListAll.push(category.ProductsView[field.ProductIds[i]]);
                  }//);*/

                var filter = new CastomFildBigComerceApi(field.Name, field.Count, field.ProductIds, field.ProductInventoryListAll, false);
                customField.CastomFields.push(filter);

                var curentfilter = new CastomFildBigComerceApi(field.Name, field.Count, field.ProductIds, field.ProductInventoryListAll, false);
                curentCustomField.CastomFields.push(curentfilter);

                var tempfilter = new CastomFildBigComerceApi(field.Name, field.Count, field.ProductIds, field.ProductInventoryListAll, false);
                tempCustomField.CastomFields.push(tempfilter);

            });

            FiltrsWithFilterImets.push(customField);
            CurrentFilters.push(curentCustomField);
            TempFilters.push(tempCustomField);

            $("#clearDiv").hide();
            //    setProductCountSrt(category.ProductsView.length);

            if (clearAll) {
                const url = new URL(window.location.href);

                url.searchParams.delete("Brand");
                url.searchParams.delete("Style");
                url.searchParams.delete("Stock")
                url.searchParams.delete("price");
                url.searchParams.delete("width");
                url.searchParams.delete("height");
                url.searchParams.delete("depth");
                url.searchParams.delete("weight");
                url.searchParams.delete("page");

                window.history.replaceState(null, null, url);

            }
        }
    });
}



function AddParametrToUrl(name, value, urlAction) {
    const url = new URL(window.location.href);

    url.searchParams.delete("page");

    CurrentFilters.forEach(function (filter) {
        url.searchParams.delete(filter.CustomFieldName);
        var checkboxes = document.getElementsByClassName(filter.CustomFieldName);
        for (var checkbox of checkboxes) {
            if (checkbox.checked) {
                url.searchParams.append(checkbox.className, checkbox.name);
            }
        }
    });

    window.history.replaceState(null, null, url);
}

function EpmtySidebarBlock() {

    var sidebarBlock = $(".sidebarBlock");
    if (sidebarBlock.length > 1) {
        sidebarBlock[1].outerHTML = "";
        sidebarBlock[0].outerHTML = "";
    }
    else if (sidebarBlock.length > 0) {
        sidebarBlock[0].outerHTML = "";
    }
}

function addSorting() {


    $("aside.page-sidebar").empty().append("<div class=\"sortDiv1\"></div>");
    $(".sortDiv1").empty().append("<label class=\"form-label\" for=\"sort\">Sort By:</label>");

    SortingList.push(new SortingItem("bestselling", "Best Selling"));
    SortingList.push(new SortingItem("featured", "Featured Items"));
    SortingList.push(new SortingItem("alphaasc", "A to Z"));
    SortingList.push(new SortingItem("alphadesc", "Z to A"));
    SortingList.push(new SortingItem("priceasc", "Price: Ascending"));
    SortingList.push(new SortingItem("pricedesc", "Price: Descending"));

    $(".sortDiv1").append(
        $('<select name="sort1" id="sort1" role="listbox" onchange=\'sortChange(this) \'  />')
            .append("<option value='bestselling'>Best Selling</option>")
            .append("<option value='featured'>Featured Items</option>")
            .append("<option value='alphaasc'>A to Z</option>")
            .append("<option value='alphadesc'>Z to A</option>")
            .append("<option value='priceasc'>Price: Ascending</option>")
            .append("<option value='pricedesc'>Price: Descending</option>")
    );
	
    $('#sort1').val(curentSorting); 	
}

var isSearchQuery = false;

function addSideBarQuery() {
    var location = window.location.href.slice(0, -1);
    //  if (location.indexOf("search_query") > 0) {

    var parentDiv = document.createElement("aside");
    parentDiv.className = "page-sidebar";
    parentDiv.id = "faceted-search-container";

    var childrenId = 2;

    if ($(".container")[2].children.length == 2) {
        childrenId = 1;
    }
    else if ($(".container")[2].children.length == 1) {
        childrenId = 0;
    }

    // $(".container")[2].children[3].insertBefore(parentDiv, $(".container")[2].children[3].firstChild)
    //$(".container")[2].children[4].insertBefore(parentDiv, $(".container")[2].children[4].firstChild);



    var pageContent = $("main.page-content").html();
    if (typeof pageContent == "undefined") {
        var page = $('section.page').find('.page-content');
        page.before(parentDiv);
        //   alert("ddd1");
    }
    else {
        $('main.page-content').before("<aside class=\"page-sidebar\" id=\"faceted-search-container\"></aside>");
        //    alert("ddd2");
    }

    $("#faceted-search-container").append("<nav><div class=\"sidebarBlock\"></div></nav>");

    // }

    //  addSideBarNew();
}

function stopLoader() {
    $('.loader_c').css('display', 'none');
    $(document.body).removeClass('body_loading');
}

var searchQuery = "";
var searchSrt = "";

var resourceContent = "";
var sidebar = "";

function GetProducts(depattament, productGrid, sorting) {
    var location = window.location.href.slice(0, -1);
    if (location.indexOf("search_query") > 0) {
        isSearchQuery = true;
    }

  


    console.log(base_url);
    productGridGlobal = productGrid;


   // var templateUrl = "https://" + base_url + "/content/OrangeFilters/producttemplate/jaxcofurnitureTemplate.txt"
    var productsViewAllUrl = "https://" + base_url + "/content/OrangeFilters/AllProducts/ProductsViewAll.json"

    const url2 = new URL(window.location.href);
    url2.searchParams.delete("page");
    window.history.replaceState(null, null, url2);

  
        // process the content...
        if (isSearchQuery) {

            $.ajax({
                url: productsViewAllUrl,
                success: function (products) {
 AddAllRange(); 
                    searchQuery = depattament;

                    var pruduct = `.productGrid .product {
  		display: inline-block!important;  
	}`;
                    var pagination2 = `.pagination-list {
  		display: inline-block!important;  
	}`;

                    var styleruduct = document.createElement("style");
                    styleruduct.innerText = pruduct;
                    document.head.appendChild(styleruduct);

                    var stylepPagination = document.createElement("style");
                    stylepPagination.innerText = pagination2;
                    document.head.appendChild(stylepPagination);


                    var shopByPrice = `.sidebarBlock {
  		display: inline-block!important;  
	}`;

                    var stylepShopByPrice = document.createElement("style");
                    stylepShopByPrice.innerText = shopByPrice;
                    document.head.appendChild(stylepShopByPrice);

                    var actionBar = `.actionBar {
  		display: inline-block!important;  
	}`;

                    var stylepActionBar = document.createElement("style");
                    stylepActionBar.innerText = actionBar;
                    document.head.appendChild(stylepActionBar);

                    var pageSidebar = `.page-sidebar {
  		display: inline-block!important;  
	}`;

                    var stylepPageSidebar = document.createElement("style");
                    stylepPageSidebar.innerText = pageSidebar;
                    document.head.appendChild(stylepPageSidebar);

                  
                    $(".actionBar").empty();

                    productsList = products;
                    //  category = products;
                    // CustomFilds = category.CustomFilds;

 $("#product-listing-container").removeClass('u-hidden');

			$("#product-listing-container").attr("style", "display:inline-block !important;");

                    var searchProducts = generateFilters(searchQuery);

                    if (searchProducts.length == 0) {
                        $(idSidebar).empty();
                    }
 AddAllRange(); 
                    //      SetAllProducts(products);
                    CustomFilds.forEach(function (curentFilter) {
                        curentFilter.CastomFields.forEach(function (curentFilter) {
                            curentFilter.ProductInventoryListAll = [];

                            curentFilter.ProductIds.forEach(function (productId) {

                                curentFilter.ProductInventoryListAll.push(searchProducts[productId]);

                            });

                        });

                    });

   		    FiltredProductsListAll = searchProducts;
                    productsListAll = searchProducts;
                    StartFill();
                    filterAll('');

                    searchSrt = depattament;

                    addFilterList(true);
                  //  sortFunc("bestselling");

   
    // FiltredProductsListAll = category.Products;
                 
                    let listPaging = GetProductByPage(1, productsListAll);

                    itemsList = "";
                    listPaging.forEach(function (product) {
                        itemsList += getProductHtmlElemrnt(product);
                    });
		
                    var pageIndex = LoadDataFromParemetrsToCheckboxes();
                    pagination(FiltredProductsListAll, pageIndex);

                   
                    $(".navList").attr("style", "display: block;");


                    $("#search-results-heading").empty();
                    $("#search-results-heading").html("<h1 class=\"page-heading\" style=\"display: block;\">" + productsListAll.length + " results for '" + depattament + "'</h1>");

                    /*	if($(".page")[1].children.length > 2)
                        {
                            $(".page")[1].children[1].remove();
                        }*/

                  //  $(".productGrid").empty();
                  //   $(".productGrid").append(itemsList);

                    addPriceInformationsOrange();
 		    stopLoader();

                    if (isMobile) {
                       $(".sortDiv").remove();
                        var filterDiv = $("#filterDiv").parent().html();
                      
                        
			 $(idSidebar).empty();
                        addSorting();
                        idSidebar = ".content1";
                        $("#filterDiv").empty();
                       
                       

                         var buttonMobile = "<button onclick=\"toggle()\" style='width: 100%; margin-top:15px;margin-bottom: 10px; padding: 10px; border: 1px solid #e7e7e7; border-radius:10px;'>Show Filters</button>";
                        $(".page-sidebar").append("<div class=\"sidebar1\">" +
                            "<div style=\"display:flex; justify-content:flex-end; width:20px; height:20px; padding:0;\">" +
                            "<img class=\"modal-close\" onclick=\"hide()\" style=\"width:20px; height:20px;\" src=\"https://" + base_url + "/content/OrangeFilters/img/close_icon.png\"></div>" +
                            "<div class=\"blocker1\"></div><div class=\"content1\" style=\"overflow-y:auto!important;\"></div></div>");

                        $(".content1").append(filterDiv);

                        sidebar = document.querySelector('.sidebar1');
                        sidebar.querySelector('.blocker1').onclick = hide;

                        $(buttonMobile).insertBefore($(".page-sidebar"));
 			


                    //    addModal(idSidebar);
                        AddAllRange(); 
                    }
                    else {
                        $(idSidebar).attr("style", "width: 25%!important;");
                    }

			sortFunc(curentSorting);

                },
                error: function (e) {

                    stopLoader();
                    $(".page-sidebar").empty();
                    var pruduct = `.productGrid .product {
  		display: inline-block!important;  
	       }`;
                    var pagination2 = `.pagination-list {
  			display: inline-block!important;  
	       }`;

                    var styleruduct = document.createElement("style");
                    styleruduct.innerText = pruduct;
                    document.head.appendChild(styleruduct);

                    var stylepPagination = document.createElement("style");
                    stylepPagination.innerText = pagination2;
                    document.head.appendChild(stylepPagination);


                    var shopByPrice = `.sidebarBlock {
  		display: inline-block!important;  
	}`;

                    var stylepShopByPrice = document.createElement("style");
                    stylepShopByPrice.innerText = shopByPrice;
                    document.head.appendChild(stylepShopByPrice);

                    var actionBar = `.actionBar {
  		display: inline-block!important;  
	}`;

                    var stylepActionBar = document.createElement("style");
                    stylepActionBar.innerText = actionBar;
                    document.head.appendChild(stylepActionBar);

                    var pageSidebar = `.page-sidebar {
  		display: inline-block!important;  
	}`;

                    var stylepPageSidebar = document.createElement("style");
                    stylepPageSidebar.innerText = pageSidebar;
                    document.head.appendChild(stylepPageSidebar);
                }
            });
        }
        else {

             if(depattament.replaceAll == undefined) return;		

              var dep = depattament.replaceAll("/", "_").toLowerCase();

            var url = "https://" + base_url + "/content/OrangeFilters/Category/" + dep + ".json";
    
            
		//url = url.replaceAll('-', '');
		console.log(url);

            $.ajax({
               
                url: url,
                success: function (products) {

		//$(".page-sidebar").attr("style", "width: 25%!important;");
                    $("#product-listing-container").removeClass('u-hidden');
			
			    AddAllRange();
                    $(".actionBar").empty();
                    SetAllProducts(products);
                    productsList = products;
                    category = products;
                    CustomFilds = category.CustomFilds;

 //$(".range").empty();
                   




                    //  $(".page-sidebar").attr("style", "width: 0%!important;");
                    //  $(".page-content").attr("style", "width: 100%!important;");
                    $(".subcat").attr("style", "float: none!important;");
			//$(".body .gb-animate-me").attr("style", "opacity: 100!important;");

 				   $(".grid-bg").attr("style", "display: flex!important;");

                    category.CustomFilds.forEach(function (curentFilter) {
                        curentFilter.CastomFields.forEach(function (curentFilter) {
                            curentFilter.ProductInventoryListAll = [];

                            curentFilter.ProductIds.forEach(function (productId) {

                                curentFilter.ProductInventoryListAll.push(products.ProductsView[productId]);

                            });

                        });

                    });


                    FiltredProductsListAll = category.Products;

                    if (category.ProductsView.length == 0) {
                        $(idSidebar).empty();
                    }

                    StartFill();

                    addFilterList(true);
                  //  sortFunc("bestselling");

                    let listPaging = GetProductByPage(1, GetProducts2());

                    itemsList = "";
                    listPaging.forEach(function (product) {
                        itemsList += getProductHtmlElemrnt(product);
                    });
 $(".productGrid").empty();

    var pageIndex = LoadDataFromParemetrsToCheckboxes();
 
 stopLoader();
                    pagination(GetProducts2(), pageIndex);
 
                    getRange(GetProducts2());

                    reloadAffirm();


                   
                    // test(window, _affirm_config, "affirm", "checkout", "ui", "script", "ready");

                  
                  

                    if (isMobile) {
                        $(".sortDiv").remove();
                        var filterDiv = $("#filterDiv").parent().html();
                      
                        
			 $(idSidebar).empty();
                        addSorting();
                        idSidebar = ".content1";
                        $("#filterDiv").empty();
                       
                       

                         var buttonMobile = "<button onclick=\"toggle()\" style='width: 100%; margin-top:15px;margin-bottom: 10px; padding: 10px; border: 1px solid #e7e7e7; border-radius:10px;'>Show Filters</button>";
                        $(".page-sidebar").append("<div class=\"sidebar1\">" +
                            "<div style=\"display:flex; justify-content:flex-end; width:20px; height:20px; padding:0;\">" +
                            "<img class=\"modal-close\" onclick=\"hide()\" style=\"width:20px; height:20px;\" src=\"https://" + base_url + "/content/OrangeFilters/img/close_icon.png\"></div>" +
                            "<div class=\"blocker1\"></div><div class=\"content1\" style=\"overflow-y:auto!important;\"></div></div>");

                        $(".content1").append(filterDiv);

                        sidebar = document.querySelector('.sidebar1');
                        sidebar.querySelector('.blocker1').onclick = hide;

                        $(buttonMobile).insertBefore($(".page-sidebar"));
 			

                    //    addModal(idSidebar);
                       AddAllRange();                    }
		     else { $(idSidebar).attr("style", "width: 25%!important;");

                        
                    }
sortFunc(curentSorting);

returtHiddenTegs();


                },
                error: function (xhr, status, error) {
                    $(".productGrid").html(productGridGlobal);

                    stopLoader();
                    ErrorJson();

                }
            });
        }
    
}

function AddAllRange()
{
 $(".range").empty();

	   addPrice("price", 40, 6470, "$");
                        addPrice("width", 30, 500, "");
                        addPrice("height", 10, 100, "");
                        addPrice("depth", 30, 590, "");
                        addPrice("weight", 4, 667, "");

}

function returtHiddenTegs(){




/*	  var containerAll = `.page {
  		            display: inline-block!important;opacity: 1;transition: opacity 0.5s ease; 
	            }`;

                    var stylercontainerAll = document.createElement("style");
                    stylercontainerAll .innerText = containerAll;
                    document.head.appendChild(stylercontainerAll);*/




	  var gridBg = `.grid-bg {
  		            display: inline-block!important;  
	            }`;

                    var styleruductGridBg = document.createElement("style");
                    styleruductGridBg.innerText = gridBg;
                    document.head.appendChild(styleruductGridBg);

                    var pruduct = `.productGrid .product {
  		            display: inline-block!important;  
	            }`;

                    var pagination2 = `.pagination-list {
  		        display: inline-block!important;  
	            }`;

                    var styleruduct = document.createElement("style");
                    styleruduct.innerText = pruduct;
                    document.head.appendChild(styleruduct);

                    var stylepPagination = document.createElement("style");
                    stylepPagination.innerText = pagination2;
                    document.head.appendChild(stylepPagination);

                    var shopByPrice = `.sidebarBlock {
  		        display: inline-block!important;  
	            }`;

                    var stylepShopByPrice = document.createElement("style");
                    stylepShopByPrice.innerText = shopByPrice;
                    document.head.appendChild(stylepShopByPrice);

                    var actionBar = `.actionBar {
  		        display: inline-block!important;  
	            }`;

                    var stylepActionBar = document.createElement("style");
                    stylepActionBar.innerText = actionBar;
                    document.head.appendChild(stylepActionBar);

                    var pageSidebar = `.page-sidebar {
  		        display: inline-block!important;  
	            }`;

                    var stylepPageSidebar = document.createElement("style");
                    stylepPageSidebar.innerText = pageSidebar;
                    document.head.appendChild(stylepPageSidebar);
}


function show() { // swipe right
    sidebar.classList.add('visible');
    document.body.style.overflow = 'hidden';
}
function hide() { // by blocker click, swipe left, or url change
    sidebar.classList.remove('visible');
    document.body.style.overflow = '';
}
function toggle() {
    sidebar.classList.contains('visible') ? hide() : show();
}


function addPriceInformationsOrange() {

    var location = window.location.href.slice(0, -1);


    if (location.indexOf("completesuitefurniture") < 0) {
        return;
    }

    $('div.productView-price, div.card-text[data-test-info-type="price"]').each(function () {
        var retPrice = $(this).find('span.price--rrp').text().replace('$', '').replace(/\n/g, "").replace(/ /g, "").replace(',', '');
        //var salePrice = $(this).find('span.price--withoutTax').text().replace('$','').replace(/\n/g, "").replace(/ /g, "").replace(',','');
        var salePrice = $(this).find('span.price--withoutTax').text().split('-');
        salePrice = salePrice[salePrice.length - 1].replace('$', '').replace(/\n/g, "").replace(/ /g, "").replace(',', '');
       // console.log(salePrice);
        var finTerm;
        var brand = $(this).parentsUntil('article.card').find('p.card-text[data-test-info-type="brandName"]').text();
        var prodName = $(this).parentsUntil('article.card').find('h3.card-title').text().toUpperCase();
     //   console.log(brand + ' ' + prodName);
        if (brand.includes('Tempur Pedic') && prodName.includes('MATTRESS')) {
            //format for financing for > 499.98
            finTerm = 60;
            var instPrice = (salePrice / finTerm).toFixed(2);
        //    console.log('(fin for > Tempur Pedic) retPrice: ' + retPrice + '; salePrice: ' + salePrice + '; instPrice: ' + instPrice + '; finTerm: ' + finTerm);
            $(this).css('display', 'none');
            if (retPrice != '') {
                $(this).after('<div id="newPrice"><span style="text-decoration: line-through; padding-right: 10px;">  $<nbsp>' + retPrice + '</span><nbsp><span><strong>$<nbsp>' + salePrice + '</strong></span><br>OR <span style="color: red;">$ ' + instPrice + ' / month for ' + finTerm + ' Months</span>');
            } else {
                $(this).after('<div id="newPrice"><span><strong>$<nbsp>' + salePrice + '</strong></span><br>OR <span style="color: red;">$ ' + instPrice + ' / month for ' + finTerm + ' Months</span>');
            }//end if
        } else if (salePrice > 1998.99) {
            //format for financing
            finTerm = 36;
            var instPrice = (salePrice / finTerm).toFixed(2);
           // console.log('(fin for > 1998.99) retPrice: ' + retPrice + '; salePrice: ' + salePrice + '; instPrice: ' + instPrice + '; finTerm: ' + finTerm);
            $(this).css('display', 'none');
            if (retPrice != '') {
                $(this).after('<div id="newPrice"><span style="text-decoration: line-through; padding-right: 10px;">  $<nbsp>' + retPrice + '</span><nbsp><span><strong>$<nbsp>' + salePrice + '</strong></span><br>OR <span style="color: red;">$ ' + instPrice + ' / month for ' + finTerm + ' Months</span>');
            } else {
                $(this).after('<div id="newPrice"><span><strong>$<nbsp>' + salePrice + '</strong></span><br>OR <span style="color: red;">$ ' + instPrice + ' / month for ' + finTerm + ' Months</span>');
            }//end if
        } else if (salePrice > 498.99) {
            //format for financing // Change Requested for 12 Month Term from 5% to 4%: 06/09/2022
            finTerm = 12;
            var instPrice = (salePrice * .04).toFixed(2);
           // console.log('(fin for > 498.99) retPrice: ' + retPrice + '; salePrice: ' + salePrice + '; instPrice: ' + instPrice + '; finTerm: ' + finTerm);
            $(this).css('display', 'none');
            if (retPrice != '') {
                $(this).after('<div id="newPrice"><span style="text-decoration: line-through; padding-right: 10px;">  $<nbsp>' + retPrice + '</span><nbsp><span><strong>$<nbsp>' + salePrice + '</strong></span><br>OR <span style="color: red;">$ ' + instPrice + ' Min. Payment /' + finTerm + ' Months</span>');
            } else {
                $(this).after('<div id="newPrice"><span><strong>$<nbsp>' + salePrice + '</strong></span><br>OR <span style="color: red;">$ ' + instPrice + ' Min. Payment /' + finTerm + ' Months</span>');
            }//end if 
        } else if (salePrice > 298.99) {
            //format for financing
            finTerm = 6;
            var instPrice = (salePrice * .05).toFixed(2);
          //  console.log('(fin for > 298.99) retPrice: ' + retPrice + '; salePrice: ' + salePrice + '; instPrice: ' + instPrice + '; finTerm: ' + finTerm);
            $(this).css('display', 'none');
            if (retPrice != '') {
                $(this).after('<div id="newPrice"><span style="text-decoration: line-through; padding-right: 10px;">  $<nbsp>' + retPrice + '</span><nbsp><span><strong>$<nbsp>' + salePrice + '</strong></span><br>OR <span style="color: red;">$ ' + instPrice + ' Min. Payment /' + finTerm + ' Months</span>');
            } else {
                $(this).after('<div id="newPrice"><span><strong>$<nbsp>' + salePrice + '</strong></span><br>OR <span style="color: red;">$ ' + instPrice + ' Min. Payment /' + finTerm + ' Months</span>');
            }//end if                
        } else {
            //format all others same...
            $(this).css('display', 'none');
            if (retPrice != '') {
                $(this).after('<div id="newPrice"><span style="text-decoration: line-through; padding-right: 10px;">  $<nbsp>' + retPrice + '</span><nbsp><span><strong>$<nbsp>' + salePrice + '</strong></span>');
            } else {
                $(this).after('<div id="newPrice"><span><strong>$<nbsp>' + salePrice + '</strong></span>');
            }//end if
        }//end if
    });
}

function generateFilters(q) {

    CustomFilds = [];
    q = q.toLowerCase();

    if(productsList.filter == undefined) return;

    const foundProducts = productsList.filter(p =>
        p.ID != 0 && (
            p.Name.toLowerCase().indexOf(q) != -1 ||
            p.CategoryUrl.toLowerCase().indexOf(q) != -1 ||
            p.BrandName.toLowerCase().indexOf(q) != -1 ||
            p.Sku.toLowerCase().indexOf(q) != -1));

    foundProducts.forEach(function (product) {

        product.CustomField.forEach(function (customFild) {

            var findCustomFild = CustomFilds.filter(c => c.CustomFieldName == customFild.Name);

            if (findCustomFild.length == 0) {
                var customField = new CustomFieldFirst(customFild.Name, [], []);
                CustomFilds.push(customField);
            }

        });

        FiltredProductsListAll.push(product);
    });

    for (let i = 0; i < foundProducts.length; i++) {

        var filter = foundProducts[i];

        filter.CustomField.forEach(function (customField) {
            var fild = CustomFilds.filter(c => c.CustomFieldName == customField.Name);

            if (fild.length != 0) {
                var filter = fild[0].CastomFields.filter(c => c.Name == customField.Value);

                if (filter.length == 0) {
                    var castomFildBigComerceApi = new CastomFildBigComerceApi(customField.Value, 0, [], [], false);

                    castomFildBigComerceApi.ProductIds.push(i);
                    //    castomFildBigComerceApi.ProductInventoryListAll.Add(viewProduct);

                    fild[0].CastomFields.push(castomFildBigComerceApi);
                }
                else if (!filter[0].ProductIds.includes(i)) {
                    filter[0].ProductIds.push(i);
                    //   filter.ProductInventoryListAll.Add(product);
                }
            }
        });
    }

    return foundProducts;
}

function ErrorJson() {

  /*  $(".actionBar").html(actionBar2);
    $(idSidebar).html(pageSidebar2);
    $(".pagination-list").html(pagination3);*/
   // $(".container").html(containerHTML);


   // $(".page").empty();
    $(".page").html(pageAllDiv);
    var gridBg = `.grid-bg {
  		            display: inline-block!important;  
	            }`;

    var styleruductGridBg = document.createElement("style");
    styleruductGridBg.innerText = gridBg;
    document.head.appendChild(styleruductGridBg);

    var pruduct = `.productGrid .product {
  		            display: inline-block!important;  
	            }`;

    var pagination2 = `.pagination-list {
  		        display: inline-block!important;  
	            }`;

    var styleruduct = document.createElement("style");
    styleruduct.innerText = pruduct;
    document.head.appendChild(styleruduct);

    var stylepPagination = document.createElement("style");
    stylepPagination.innerText = pagination2;
    document.head.appendChild(stylepPagination);

    var shopByPrice = `.sidebarBlock {
  		        display: inline-block!important;  
	            }`;

    var stylepShopByPrice = document.createElement("style");
    stylepShopByPrice.innerText = shopByPrice;
    document.head.appendChild(stylepShopByPrice);

    var actionBar = `.actionBar {
  		        display: inline-block!important;  
	            }`;

    var stylepActionBar = document.createElement("style");
    stylepActionBar.innerText = actionBar;
    document.head.appendChild(stylepActionBar);

    var pageSidebar = `.page-sidebar {
  		        display: inline-block!important;  
	            }`;

    var stylepPageSidebar = document.createElement("style");
    stylepPageSidebar.innerText = pageSidebar;
    document.head.appendChild(stylepPageSidebar);
}


function addPrice(name, min, max, prefix) {

    var filter = "<div id=\"range" + name + "\" class=\"filter_li\">" +
        "</br><span id=\"" + name + "_range\" class=\"price_range\">" + name + " Range: " + prefix + min + " - " + prefix + max + "</span></br>" +
        "<input placeholder=\"Min.\" required=\"\" style =\"width: 95px;\" id='minval" + name + "' class=\"minval\" type=\"number\" value=\"\" min=\"" + min + "\" max=\"" + max + "\">&nbsp;" +
        "<input required=\"\" placeholder=\"Max.\" style =\"width: 95px;\" type=\"number\" id='maxval" + name + "'min=\"" + min + "\" max=\"" + max + "\" class=\"maxval\">&nbsp;" +
        "<input class=\"button_price1\" type=\"button\" onclick=\"filterAll(this);\" style =\"width:60px;\" name='" + name + "' value=\"Go\"><div class=\"form-inlineMessage\" style=\"\"></div>" +
        "<div id='minMaxIsRequired" + name + "' style =\"display: none;color:red;\" > Min. or Max. " + name + " is required.</div></div>";

    $(".range").append(filter);
}
// Range

function getRange(products) {

   
    setRange(products);
    products = priceGo(products);
    products = weightGo(products);
    products = widthGo(products);
    products = depthGo(products);
    products = heightGo(products);

    setRange(products);

    return products;
}


var minval = 0;
var maxvall = 0;

function setRange(products) {
    // check(1);
    var productsAll = [];

    products.forEach(function (product) {
        productsAll.push(product)
    });

    if (productsAll.length == 0) return;

    productsAll.sort((a, b) => a.SalePrice > b.SalePrice ? 1 : -1);

    //  productsAll = productsAll.filter( f => f.Price > 0); 	


    if (productsAll[0].SalePriceStr != undefined) {
        minval = productsAll[0].SalePriceStr;
        maxvall = productsAll[productsAll.length - 1].SalePriceStr;
    }
    else {
        minval = productsAll[0].SalePrice;
        maxvall = productsAll[productsAll.length - 1].SalePrice;
    }


    $("#price_range").text("Price Range: $" + minval.replace("$", "") + " - " + "$" + maxvall.replace("$", ""));

    var inputMinval = document.getElementById("minvalprice");
    inputMinval.min = minval;
    inputMinval.max = maxvall;
    var inputMaxval = document.getElementById("maxvalprice");
    inputMaxval.min = minval;
    inputMaxval.max = maxvall;

    if (maxvalprice == "" || maxvalprice < minval)
    {
	maxvalprice = minval;
	$("#maxvalprice").val("");
    }

    if (inputMaxval.min == 0 && inputMinval.max == 0) {
        $("#rangeprice").hide();
    }
    else {
        $("#rangeprice").show();
    }

    productsAll.sort((a, b) => a.Weight > b.Weight ? 1 : -1);
    minval = productsAll[0].WeightStr;
    maxvall = productsAll[productsAll.length - 1].WeightStr;
    $("#weight_range").text("Weight Range: " + minval + " - " + maxvall);

    
	

    var inputMinval = document.getElementById("minvalweight");
    inputMinval.min = Math.floor(minval);
    inputMinval.max = Math.floor(maxvall);
    var inputMaxval = document.getElementById("maxvalweight");
    inputMaxval.min = Math.ceil(minval);
    inputMaxval.max = Math.ceil(maxvall);

    if (maxvalweight == "" || maxvalweight < minval)
    {
	maxvalweight = minval;
	$("#maxvalweight").val("");
    }

    if (inputMaxval.min == 0 && inputMinval.max == 0) {
        $("#rangeweight").hide();
    }
    else {
        $("#rangeweight").show();
    }


    productsAll.sort((a, b) => a.Width > b.Width ? 1 : -1);
    minval = productsAll[0].WidthStr;
    maxvall = productsAll[productsAll.length - 1].WidthStr;
    $("#width_range").text("Width Range: " + minval + " - " + maxvall);

    var inputMinval = document.getElementById("minvalwidth");
    inputMinval.min = Math.floor(minval);
    inputMinval.max = Math.floor(maxvall);
    var inputMaxval = document.getElementById("maxvalwidth");
    inputMaxval.min = Math.ceil(minval);
    inputMaxval.max = Math.ceil(maxvall);


    if (inputMaxval.min == 0 && inputMinval.max == 0) {
        $("#rangewidth").hide();
    }
    else {
        $("#rangewidth").show();
    }

    productsAll.sort((a, b) => a.Depth > b.Depth ? 1 : -1);
    minval = productsAll[0].DepthStr;
    maxvall = productsAll[productsAll.length - 1].DepthStr;
    $("#depth_range").text("Depth Range: " + minval + " - " + maxvall);

    var inputMinval = document.getElementById("minvaldepth");
    inputMinval.min = Math.floor(minval);
    inputMinval.max = Math.floor(maxvall);
    var inputMaxval = document.getElementById("maxvaldepth");
    inputMaxval.min = Math.ceil(minval);
    inputMaxval.max = Math.ceil(maxvall);

    if (inputMaxval.min == 0 && inputMinval.max == 0) {
        $("#rangedepth").hide();
    }
    else {
        $("#rangedepth").show();
    }

    productsAll.sort((a, b) => a.Height > b.Height ? 1 : -1);
    minval = productsAll[0].HeightStr;
    maxvall = productsAll[productsAll.length - 1].HeightStr;
    $("#height_range").text("Height Range: " + minval + " - " + maxvall);

    var inputMinval = document.getElementById("minvalheight");
    inputMinval.min = Math.floor(minval);
    inputMinval.max = Math.floor(maxvall);
    var inputMaxval = document.getElementById("maxvalheight");
    inputMaxval.min = Math.ceil(minval);
    inputMaxval.max = Math.ceil(maxvall);

    if (inputMaxval.min == 0 && inputMinval.max == 0) {
        $("#rangeheight").hide();
    }
    else {
        $("#rangeheight").show();
    }
}

var minvalprice = "";
var maxvalprice = "";
function priceGo(products) {

    minvalprice = $("#minvalprice").val();
    maxvalprice = $("#maxvalprice").val();

    if (minvalprice == "" && maxvalprice == "") {
        return products;
    }
    var filteredValue = products;

    if (minvalprice != "" && maxvalprice != "") {
        filteredValue = products.filter(items => {
            return items.SalePrice >= minvalprice && items.SalePrice <= maxvalprice
        })
    }
    else if (minvalprice != "") {
        filteredValue = products.filter(items => {
            return items.SalePrice >= minvalprice
        })
    }
    else if (maxvalprice != "") {
        filteredValue = products.filter(items => {
            return items.SalePrice <= maxvalprice
        })
    }
    

    return filteredValue;
}

var minvalweight = "";
var maxvalweight = "";
function weightGo(products) {

    minvalweight = $("#minvalweight").val();
    maxvalweight = $("#maxvalweight").val();

    if (minvalweight == "" && maxvalweight == "") {
        return products;
    }   

    if (minvalweight != "" && maxvalweight != "") {
        filteredValue = products.filter(items => {
            return items.Weight >= minvalweight && items.Weight <= maxvalweight
        })
    }
    else if (minvalweight != "") {
        filteredValue = products.filter(items => {
            return items.Weight >= minvalweight
        })
    }
    else if (maxvalweight != "") {
        filteredValue = products.filter(items => {
            return items.Weight <= maxvalweight
        })
    }

    return filteredValue;
}

var minvalprice = "";
var maxvalprice = "";
function priceGo(products) {

    minvalprice = $("#minvalprice").val();
    maxvalprice = $("#maxvalprice").val();

    if (minvalprice == "" && maxvalprice == "") {
        return products;
    }
    var filteredValue = products;

    if (minvalprice != "" && maxvalprice != "") {
        filteredValue = products.filter(items => {
            return items.SalePrice >= minvalprice && items.SalePrice <= maxvalprice
        })
    }
    else if (minvalprice != "") {
        filteredValue = products.filter(items => {
            return items.SalePrice >= minvalprice
        })
    }
    else if (maxvalprice != "") {
        filteredValue = products.filter(items => {
            return items.SalePrice <= maxvalprice
        })
    }
    

    return filteredValue;
}

var minvalweight = "";
var maxvalweight = "";
function weightGo(products) {

    minvalweight = $("#minvalweight").val();
    maxvalweight = $("#maxvalweight").val();

    if (minvalweight == "" && maxvalweight == "") {
        return products;
    }   

    if (minvalweight != "" && maxvalweight != "") {
        filteredValue = products.filter(items => {
            return items.Weight >= minvalweight && items.Weight <= maxvalweight
        })
    }
    else if (minvalweight != "") {
        filteredValue = products.filter(items => {
            return items.Weight >= minvalweight
        })
    }
    else if (maxvalweight != "") {
        filteredValue = products.filter(items => {
            return items.Weight <= maxvalweight
        })
    }

    return filteredValue;
}

var minvalwidth;
var maxvalwidth;
function widthGo(products) {

    minvalwidth = $("#minvalwidth").val();
    maxvalwidth = $("#maxvalwidth").val();

    if (minvalwidth == "" && maxvalwidth == "") {
        return products;
    }   

    if (minvalwidth != "" && maxvalwidth != "") {
        filteredValue = products.filter(items => {
            return items.Width >= minvalwidth && items.Width <= maxvalwidth
        })
    }
    else if (minvalwidth != "") {
        filteredValue = products.filter(items => {
            return items.Width >= minvalwidth
        })
    }
    else if (maxvalwidth != "") {
        filteredValue = products.filter(items => {
            return items.Width <= maxvalwidth
        })
    }

    return filteredValue;
}

var minvaldepth;
var maxvalwidth;
function depthGo(products) {

    minvaldepth = $("#minvaldepth").val();
    maxvaldepth = $("#maxvaldepth").val();

    if (minvaldepth == "" && maxvaldepth == "") {
        return products;
    }

    if (minvaldepth != "" && maxvaldepth != "") {
        filteredValue = products.filter(items => {
            return items.Width >= minvaldepth && items.Width <= maxvaldepth
        })
    }
    else if (minvaldepth != "") {
        filteredValue = products.filter(items => {
            return items.Width >= minvaldepth
        })
    }
    else if (maxvaldepth != "") {
        filteredValue = products.filter(items => {
            return items.Width <= maxvaldepth
        })
    }   

    return filteredValue;
}

var minvalheight;
var maxvalheight;
function heightGo(products) {

    minvalheight = $("#minvalheight").val();
    maxvalheight = $("#maxvalheight").val();

    if (minvalheight == "" && maxvalheight == "") {
        return products;
    }    

    if (minvalheight != "" && maxvalheight != "") {
        filteredValue = products.filter(items => {
            return items.Width >= minvalheight && items.Width <= maxvalheight
        })
    }
    else if (minvalheight != "") {
        filteredValue = products.filter(items => {
            return items.Width >= minvalheight
        })
    }
    else if (maxvalheight != "") {
        filteredValue = products.filter(items => {
            return items.Width <= maxvalheight
        })
    }

    return filteredValue;
}

function rangeGo(name) {

    var minval = $("#minval" + name).val();
    var maxval = $("#maxval" + name).val();

    if (minval == "" && maxval == "") {
        $('#minMaxIsRequired' + name).show();
        $('#minMaxIsRequired' + name).text("Min.and Max. " + name + " is required.");
        return false;
    }

  /* if (minval == "") {
        $('#minMaxIsRequired' + name).show();
        $('#minMaxIsRequired' + name).text("Min. " + name + " is required.");
        return;
    }

    if (maxval == "") {
        $('#minMaxIsRequired' + name).show();
        $('#minMaxIsRequired' + name).text("Max. " + name + " is required.");
        return;
    }
    */
    $('#minMaxIsRequired' + name).hide();

    const url = new URL(window.location.href);
    url.searchParams.delete(name);
    url.searchParams.append(name, minval + "-" + maxval);

    window.history.replaceState(null, null, url);

    return true;
}
function clearRange() {

    $("#minvalprice").val('');
    $("#maxvalprice").val('');

    $("#minvalwidth").val('');
    $("#maxvalwidth").val('');

    $("#minvalheight").val('');
    $("#maxvalheight").val('');

    $("#minvaldepth").val('');
    $("#maxvaldepth").val('');

    $("#minvalweight").val('');
    $("#maxvalweight").val('');
}

function getIndexSortting(sortName) {

    for (let i = 0; i < SortingList.length; i++) {
        if (SortingList[i].Name == sortName) return i;
    }

    return 0;
}

function OpenModal(filterTypeId) {
    stopLoader();
    generateFiltersForModal(filterTypeId);
$("a.addItemToList").on("click", modalFilterClick);


    $(".modal-login").css('display', 'flex');
    setTimeout(function () {
        $(".modal-login").addClass('open');
    }, 10)
}

function addFilterList(isFirst) {

    if (CurrentFilters.length == 0) return;
    $("#filterDiv").empty().append("</br>");


    // if (FiltredProductsListAll.length == 0) return;
    var customFildCAtegory = "";
    var customFildSize = "";

    var sizeIdx = 0;
    for (let k = 0; k < CurrentFilters.length; k++) {

        //    customFildCAtegoty = CurrentFilters[k];

        if (CurrentFilters[k].CustomFieldName == "Category") {
            customFildCAtegory = CurrentFilters[k];
        }
	else if(CurrentFilters[k].CustomFieldName == "Size"){
		customFildSize = CurrentFilters[k];
             sizeIdx = k;
		
	}
    }
     
    
    
    var location = window.location.href.slice(0, -1);
    CurrentFilters = CurrentFilters.filter(person => person.CustomFieldName != 'Category');

    if (location.indexOf('completesuitefurniture.com') != -1 && location.indexOf('completesuitefurniture.com/search.php') != -1) {
        CurrentFilters.unshift(customFildCAtegory);
    }
    else {
        CurrentFilters.unshift(customFildCAtegory);
    }

    if(customFildSize != '' && sizeIdx != 1)
	{
  		// CurrentFilters = CurrentFilters.filter(person => person.CustomFieldName != 'Size');
   		// CurrentFilters.splice(1, 0, customFildSize);
		var t =0;
	}

    for (let t = 0; t < CurrentFilters.length; t++) {
        var customFild = CurrentFilters[t];

	var isVisable = true;
	for (let f = 0; f < Settings.FiltersViewModels.length; f++) {
	
       		if(!Settings.FiltersViewModels[f].IsChecked && Settings.FiltersViewModels[f].Text == CurrentFilters[t].CustomFieldName)
			{ isVisable = false; }
	}

        if(!isVisable) { continue; }	

    /*   if (t == 0 && CurrentFilters[t + 1].CastomFields.length < 2 && CurrentFilters[t + 1].CustomFieldName == "Size") {
            continue;
        }*/

        if (customFild.CustomFieldName == "Size" && customFild.CastomFields.length < 2) {
            continue;
        }

         if (customFild.CustomFieldName == "Category" && customFild.CastomFields.length < 3) {
            continue;
        }

	if (customFild.CustomFieldName == "Brand" && customFild.CastomFields.length < 2) {
            continue;
        }
       
        customFild.CastomFields.sort((a, b) => a.Name > b.Name ? 1 : -1);


        var tmpHTML = "";

        var k = 0;
        var isChecked = false;
        try {
            for (let i = 0; i < customFild.CastomFields.length; i++) {


		 var filterName =  customFild.CastomFields[i].Name;
	/*if (customFild.CustomFieldName == "Category") {
          filterName = filterName.substring(1);
        }*/
	if (filterName[0]  == "1" && customFild.CustomFieldName == "Category") {
          filterName = filterName.substring(1);
        }


                if (k >= ItemsViewDefaultCount && !customFild.CastomFields[i].IsChecked) continue;

                var checkedStr = "";
                if (customFild.CastomFields[i].IsChecked) {
                    checkedStr = "checked";
                    isChecked = true;
                }             

		var forName  

                if (customFild.CastomFields[i].ProductInventoryListAll.length > 0 || customFild.CastomFields[i].IsChecked || isFirst) {
                    tmpHTML += "<input type=\"checkbox\" " + checkedStr + " class=\"" + customFild.CustomFieldName +
                        "\" id =\"scales" + customFild.CustomFieldName + i +"\" name=\"" + customFild.CastomFields[i].Name +
                        "\" onchange=\"filterAll(this)\" style=\"padding-right:10px;display: inline-block!important; \">&nbsp<label for =\"scales" + customFild.CustomFieldName + i + "\">" + " " +
                      filterName  + "(" + customFild.CastomFields[i].ProductInventoryListAll.length + ") </label></br>";

                    k++;
                }

            }

        }
        catch (er) {
            console.log(er)

        }     

        if (k > 0) {

            var colButton = "class=\"collapse in\" aria-expanded=\"false\"";
            var colDiv = "aria-expanded=\"false\" class=\"collapse\"";

            var filtered = collapseList.filter(function (el) { return el == customFild.CustomFieldName; });
            var conInx = "+";

           if (filtered.length == 0) {
               col = "class=\"collapse in\" aria-expanded=\"true\"";
               colDiv = "aria-expanded=\"true\" class=\"collapse in\"";
               conInx = "-";
            }
            
            var top = "<div id='filterApp" + customFild.CustomFieldName.replaceAll(" ", "") + "' class=\"filterApp\"><h1><label ><button style=\"margin-left:-7px;text-align: left;\" id=\"" + customFild.CustomFieldName.replaceAll(" ", "")
 + "id\" type=\"button\" data-toggle=\"collapse\" data-target=\"#demo" 
                + t + "\"" + col + " onclick=\"clickPlus('" + customFild.CustomFieldName + "')\">" + customFild.CustomFieldName
                + " " + conInx + " </button></label></h1>"

            tmpHTML = "" +
                "<div id=\"demo" + customFild.CustomFieldName.replaceAll(" ", "") + "\"  " + colDiv + ">" + tmpHTML;
        }       
        if (k + 1 > ItemsViewDefaultCount) {
            tmpHTML += "<div class='showMoreDiv'><button type=\"button\" data-id='" + t + "'  onclick=\"OpenModal('" + t + "')\">Show More</button></div>";
        }

	if(tmpHTML != "")
	{
        	$("#filterDiv").append(top + tmpHTML + "</div>");
 	}
    }

    var sizeDiv = $("#filterAppSize").html();

    $("#filterAppSize").remove();
    $(sizeDiv).insertAfter($("#filterAppCategory"));


}


var collapseList = [];
function clickPlus(filterNameSrt) {


    var filterName = filterNameSrt.replaceAll(" ", "")

    var filtered = collapseList.filter(function (el) { return el == filterName; });

    if (filtered.length > 0) {

         $.each(collapseList, function (i) {
             if (collapseList[i] == filterName) {
                 collapseList.splice(i, 1);
                 return false;
             }
         });

	$("#demo" + filterName).show();
        $("#" + filterName + "id").html(filterNameSrt + " -");

    }
    else {
        collapseList.push(filterName);
	$("#demo" + filterName ).hide();
	$("#" + filterName + "id").html(filterNameSrt + " +");


    }
}

var filterFilter = [];
function AllFiltres(filter) {

    var filterFilterLocal = [];
    if (priceMin == -1 && priceMax == -1) return filter;

    var localFilter = filter;

    for (let i = 0; i < filter.length; i++) {
        var productInventoryListAll = [];

        for (let j = 0; j < filter[i].ProductInventoryListAll.length; j++) {

            if (filter[i].ProductInventoryListAll[j].Price >= priceMin && filter[i].ProductInventoryListAll[j].Price <= priceMax) {
                productInventoryListAll.push(filter[i].ProductInventoryListAll[j]);
            }
        }

        var f = new FilterColor(productInventoryListAll, filter[i].ColorName, productInventoryListAll.length);

        filterFilterLocal.push(f);

    }

    return filterFilterLocal;
}

function setProductCountSrt(count) {
    if (searchQuery != "") {
        $("#search-results-heading").html("<h1 class=\"page-heading\" style=\"display: block;\">" + count + " results for '" + searchQuery + "'</h1>");
    }
}

function checkFilter(item) {

    CurentFilterName = item.className;

    if (item.checked) {

        const action = UrlAct.Add;

        AddParametrToUrl(item.className, item.name, action);
    }
    else {
        const action = UrlAct.Delete;

        AddParametrToUrl(item.className, item.name, action);
    }

    var atherCurentFilterName = "";

    var itemsList = "";

    var checkedFilters = ""
    FiltredProductsListAll = [];
    slectedCurentFilters = [];

    var isChecked = false;
    var isCurentFilterChecked = false;

    FiltrsWithFilterImets.forEach(function (filter) {
        var checkboxes = document.getElementsByClassName(filter.CustomFieldName);
        for (var checkbox of checkboxes) {
            if (checkbox.checked) {
                isChecked = true;
            }

            if (checkbox.checked && filter.CustomFieldName == CurentFilterName) {
                isCurentFilterChecked = true;
            }
        }

        if (filter.CustomFieldName != CurentFilterName && isChecked) {
            atherCurentFilterName = filter.CustomFieldName;
        }
    });

    if (!isCurentFilterChecked && isChecked) {
        CurentFilterName = atherCurentFilterName;
    }

    if (!isChecked) {
        LoadStart(true);
        $("#clearDiv").hide();
        return;
    }

    $("#clearDiv").show();

    if (isCurentFilterChecked) {
        CurrentFilters.forEach(function (filter) {
            if (CurentFilterName != filter.CustomFieldName) {

                filter.CastomFields.forEach(function (nunCurrentField) {
                    nunCurrentField.ProductInventoryListAll = [];
                });
            }
        });

        var curentCheckboxes = document.getElementsByClassName(CurentFilterName);
        if (isCurentFilterChecked) {
            for (let t = 0; t < curentCheckboxes.length; t++) {
                if (curentCheckboxes[t].name == item.name) {
                    curentCheckboxes[t].checked = item.checked;
                }
            }
        }
        // if curent filter checked
        CurrentFilters.forEach(function (filter) {

            if (CurentFilterName == filter.CustomFieldName) {
                for (let i = 0; i < filter.CastomFields.length; i++) {

                    if (CurentFilterName == filter.CustomFieldName) {
                        for (let c = 0; c < curentCheckboxes.length; c++) {
                            if (curentCheckboxes[c].name == filter.CastomFields[i].Name) {
                                filter.CastomFields[i].IsChecked = curentCheckboxes[c].checked;
                            }
                        }
                    }

                    try {
                        if (filter.CastomFields[i].IsChecked) {
                            for (let j = 0; j < FiltrsWithFilterImets.length; j++) {

                                if (CurentFilterName != FiltrsWithFilterImets[j].CustomFieldName || !isCurentFilterChecked) {
                                    for (let k = 0; k < CurrentFilters[j].CastomFields.length; k++) {

                                        if (CurentFilterName != FiltrsWithFilterImets[j].CastomFields[k].CustomFieldName) {
                                            var nunCurrentField = FiltrsWithFilterImets[j].CastomFields[k];
                                            var products = GetNonCurentFiltes(nunCurrentField, CurentFilterName, filter.CastomFields[i].Name);

                                            products.forEach(function (product) {
                                                CurrentFilters[j].CastomFields[k].ProductInventoryListAll.push(product);
                                            });
                                        }
                                    }
                                }

                            }
                        }
                    }
                    catch (err) {
                        var f = err;
                    }
                }
            }
        });
    }
    else {
        if (!isRangeClick) {
            FullSecondFilter(item);
            SetFiltrsFormCheckboxesIfCurentAllUncheced(item);
        }
    }

    FiltredProductsListAll = [];
    CurrentFilters.forEach(function (filter) {
        if (CurentFilterName == filter.CustomFieldName || !isCurentFilterChecked) {
            filter.CastomFields.forEach(function (curentFilter) {
                if (curentFilter.IsChecked) {
                    curentFilter.ProductInventoryListAll.forEach(function (product) {
                        FiltredProductsListAll.push(product);
                    });
                }
            });
        }
    });

    addFilterList(false);

    sessionStorage.setItem('checkedFilters', checkedFilters)

    if (isChecked) {

        //sortFunc(curentSorting);
        check(1);
        setProductCountSrt(FiltredProductsListAll.length);
    }
    else {
        setProductCountSrt(productGridGlobal.length);
        $(".productGrid").empty();
        $(".productGrid").append(productGridGlobal);
        pagination(productsListAll, 1)
    }
}

function LoadStart() {
    //window.history.pushState(null, null, window.location.pathname);
    FiltredProductsListAll = productsListAll;
    $("#filterDiv").empty();
    StartFill();
    addFilterList(true);

    let listPaging = GetProductByPage(1, productsListAll);
    getRange(productsListAll);
    setRange(productsListAll)

    itemsList = "";
    listPaging.forEach(function (product) {
        itemsList += getProductHtmlElemrnt(product);
    });

    pagination(productsListAll, 1);


fillProductGrid(listPaging);
  //  $(".productGrid").empty();
   // $(".productGrid").append(itemsList);
    clearRange();
}

function FullSecondFilter(curentFilterItem) {

    FiltrsWithFilterImets.forEach(function (cleanFilter) {
        CurrentFilters.forEach(function (curentFilter) {
            if (cleanFilter.CustomFieldName == curentFilter.CustomFieldName && cleanFilter.CustomFieldName != curentFilterItem.className) {

                curentFilter.CastomFields = [];
                cleanFilter.CastomFields.forEach(function (field) {

                    curentFilter.ProductInventoryListAll = [];
                    curentFilter.ProductIds = [];

                    var productInventoryListAll = [];
                    var productIds = [];

                    for (var i = 0; i < field.ProductIds.length; i++) {
                        productIds.push(category.ProductsView[field.ProductIds[i]]);
                        productInventoryListAll.push(category.ProductsView[field.ProductIds[i]]);
                    }

                    var filter = new CastomFildBigComerceApi(field.Name, field.Count, productIds, productInventoryListAll, false);
                    curentFilter.CastomFields.push(filter);
                });
            }
            else {
                curentFilter.CastomFields.forEach(function (field) {
                    field.IsChecked = false;
                });
            }
        });
    });
}

function SetFiltrsFormCheckboxesIfCurentAllUncheced(curentFilter) {
    CurrentFilters.forEach(function (filter) {

        var checkboxes = document.getElementsByClassName(filter.CustomFieldName);
        for (var checkbox of checkboxes) {
            if (curentFilter.className == filter.CustomFieldName) {
                checkbox.checked = false;
            }
            else {
                filter.CastomFields.forEach(function (item) {
                    if (item.Name == checkbox.name) {
                        item.IsChecked = checkbox.checked;
                    }
                });
            }
        }
    });
}

function GetNonCurentFiltes(customField, customFieldName, customFieldValue) {

    var products = [];

    // ??? ...

    try {
        customField.ProductInventoryListAll.forEach(function (product) {
            try {
                product.CustomField.forEach(function (field) {

                    if (field.Name == customFieldName && field.Value == customFieldValue) {
                        products.push(product);
                        return;
                    }
                });
            } catch (err) {
                var f = err;
            }
        });
    } catch (err) {
        var f = err;
    }

    return products;
}

function FactoryAllCollorsFiltres() {

    category.CollorsCount.forEach(function (filter) {
        AllCollorsFiltres.push(new FilterColor(filter.ProductInventoryListAll, filter.ColorName, filter.Count, false));
    });
}

function SetAllProducts(colorsWithProducts) {
    productsListAll = [];

    colorsWithProducts.ProductsView.forEach(async (product) => {
        productsListAll.push(product);
    });
}

function filter() {
    readTextFile("/filter/produts.json", function (text) {

        var data = JSON.parse(text);
        var itemsList = "";
        var pathArray = window.location.pathname.split('/');

        for (let i = 0; i < data.length; i++) {

            if (data[i].CategoryName == "Bedroom-Bedroom Sets-Call King") {
                category = data[i];
                addFilterList(category.CollorsCount)

                break;
            }
        }
    });
}

function getPageIndexFromUrl() {
    const searchParams = new URLSearchParams(window.location.href);

    try {
        var pageIndex = searchParams.get("pageCount");

        if (pageIndex == null || pageIndex == 'true') return 1;

        return pageIndex;
    }
    catch (e) {
        return 1;
    }
}


function pagination(items, curentPadeOndex) {
    //CurentPageIndex = curentPadeOndex;
    const url = new URL(window.location.href);
    url.searchParams.delete("pageCount");
    url.searchParams.append("pageCount", curentPadeOndex);

    window.history.replaceState(null, null, url);

    var pageIndex = Math.ceil(items.length / 12);

    $(".pagination").empty();
    $("#nextBottom").empty();
    if (pageIndex == 1) return;

      var top = "<ul class=\"pagination-list\" style=\"width:100% !important;\">";

    var indexHtml = "";
    let indexI = 0;

    var startIndex = curentPadeOndex - 10;
    if (startIndex < 0) startIndex = 0;

    var endIndex = 7;
    endIndex = parseInt(endIndex) + parseInt(curentPadeOndex);
    if (endIndex > pageIndex) endIndex = pageIndex;

    for (let i = startIndex; i < endIndex; i++) {

        indexI = i + 1;

        var classString = "class=\"pagination-item\" data-pagination-current-page-link";
        if (indexI == curentPadeOndex) {
            indexHtml += "<li class=\"pagination-item pagination-item--current\"><a class=\"pagination-link\" href=\"/?amp;page=1\" data-faceted-search-facet=\"\" aria-current=\"page\" data-pageindex='" + indexI + "' data-pagination-current-page-link=\"\" aria-label=\"Page " + indexI + " of 6\">" + indexI + "</a></li>";
        }
        else {
            indexHtml += "<li " + classString + " >" +

                "<a class=\"pagination-link\" data-pageindex='" + indexI + "' href=\"/?amp;page=1\" data-faceted-search-facet=\"\" aria-current=\"page\" data-pagination-current-page-link=\"\" aria-label=\"Page " + indexI + " of 6\">" +
                indexI.toString() + "</a></li>";
        }
    }

    var nextIndex = parseInt(curentPadeOndex) + 1;

    if (nextIndex > pageIndex) {
        nextIndex = pageIndex;
    }

    if (items.length > 0) {
        var bottom = "<li class=\"pagination-item pagination-item--next\"><div id=\"nextBottom\">" +
            "<a class=\"pagination-link\" data-pageindex=\"" + nextIndex + "\" href=\"\" data-faceted-search-facet=\"\" aria-label=\"Next\">" +
            " Next" +
            "<i class=\"icon\" data-pageindex=\"" + nextIndex + "\" aria-hidden=\"true\">" +
            "<svg class=\"pagination-link\" data-pageindex=\"" + nextIndex + "\"><use data-pageindex=\"" + nextIndex + "\" xmlns:xlink=\"http://www.w3.org/1999/xlink\" xlink:href=\"#icon-chevron-right\"></use></svg>" +
            "</i></a> </div></li>" +
            "</ul>";

        $(".pagination").append(top + indexHtml + bottom);

    }

	$("a.pagination-link").on("click", paginationSlovly);
}

function paginationSlovly(event) {
    event.preventDefault();
    var nextIndex = $(event.target).data('pageindex');
    check(nextIndex);

    var productGridTop = $(".productGrid").position().top;
    productGridTop = $(".productGrid").offset().top
    $("html, body").animate({ scrollTop: productGridTop }, "slow");
    reloadAffirm();

    return false;
}

function check(curentPage) {

    var products = GetProducts2();

    pagination(products, curentPage);

    let listPaging = GetProductByPage(curentPage, products);
fillProductGrid(listPaging);
 /*   itemsList = "";
    listPaging.forEach(function (product) {
        itemsList += getProductHtmlElemrnt(product);
    });

    $(".productGrid").empty();
    $(".productGrid").append(itemsList);*/


    addPriceInformationsOrange();
    reloadAffirm();
    // test(window, _affirm_config, "affirm", "checkout", "ui", "script", "ready");
    return false;
}

var Sorting = ""
var curentSorting = "featured";

function sortChange(select) {

    const url = new URL(window.location.href);
    url.searchParams.delete("arg");
    url.searchParams.append("arg", select.value);

    window.history.replaceState(null, null, url);

    if(select.value != undefined)
{
    curentSorting = select.value;
}    
sortFunc(curentSorting);
    check(1);
}

function sortFunc(sortStr) {

    var products = GetProducts2();


    var itemsList = "";
    if (sortStr == "bestselling") {
        products.sort((a, b) => a.TotalSold > b.TotalSold ? 1 : -1);
    }
    else if (sortStr == "featured") {
        products.sort((a, b) => a.SortOrder > b.SortOrder ? 1 : -1);
    }
    else if (sortStr == "alphaasc") {
        products.sort((a, b) => a.Name > b.Name ? 1 : -1);
    }
    else if (sortStr == "alphadesc") {
        products.sort((a, b) => a.Name < b.Name ? 1 : -1);
    }
    else if (sortStr == "priceasc") {
        products.sort((a, b) => a.SalePrice > b.SalePrice ? 1 : -1);
    }
    else if (sortStr == "pricedesc") {
        products.sort((a, b) => a.SalePrice < b.SalePrice ? 1 : -1);
    }


    let listPaging = GetProductByPage(1, products);

    listPaging.forEach(function (product) {
        itemsList += getProductHtmlElemrnt(product);
    });

    // AddParametrToUrl();

    $(".productGrid").empty();
    $(".productGrid").append(itemsList);
}

function GetParametrs() {
    const queryString = window.location.search;
    const urlParams = new URLSearchParams(queryString);

    var urls = [];

    for (var entry of urlParams.entries()) {
        urls.push(entry);
    }

    return urls;
}

var NeedToCallfillProductGrid = false;
function LoadDataFromParemetrsToCheckboxes() {
$("#clearDiv").hide();
    var urls = GetParametrs();
    var pageIndex = 1;
    var sort = curentSorting;

    var priceMax = 0;
    var proceMin = 0;

    var widthMax = 0;
    var widthMin = 0;

    var heightMax = 0;
    var heightMin = 0;

    var depthMax = 0;
    var depthMin = 0;

    var weightMax = 0;
    var weightMin = 0;

    FiltrsWithFilterImets.forEach(function (filter) {
        var checkboxes = document.getElementsByClassName(filter.CustomFieldName);
        for (var checkbox of checkboxes) {
            for (var url of urls) {
                if (url[0] == checkbox.className && url[1] == checkbox.name) {
                    checkbox.checked = true;
                    filterAll(checkbox);
                }
                else if (url[0] == "pageCount") {
                    pageIndex = url[1];
                }
                else if (url[0] == "arg") {
                    sort = url[1];
                }
                else if (url[0] == "price") {
                    fillRangeRapametrs(url[1], "price");
                }
                else if (url[0] == "width") {
                    fillRangeRapametrs(url[1], "width");
                }
                else if (url[0] == "height") {
                    fillRangeRapametrs(url[1], "height");
                }
                else if (url[0] == "depth") {
                    fillRangeRapametrs(url[1], "depth");
                }
                else if (url[0] == "weight") {
                    fillRangeRapametrs(url[1], "weight");
                }
            }
        }
    });

    var selectSort = document.querySelector("#sort");

    filterAll('');
    var indexSorting = getIndexSortting(sort)
    if (selectSort != null) {
        selectSort[indexSorting].selected = true;
        sortChange(selectSort);
    }
    else {
       /* curentSorting = "bestselling";
        sortChange("bestselling");*/
    }

    check(pageIndex);

    NeedToCallfillProductGrid = true;   
    fillProductGrid(GetProductByPage(1, GetProducts2()));

    return pageIndex;
}

function fillRangeRapametrs(url, name) {
    var minmax = url.split("-");
    if (minmax.length == 2) {

        $("#minval" + name).val(minmax[0]);
        $("#maxval" + name).val(minmax[1]);
    }
}

function GetProducts2() {

    if (FiltredProductsListAll != null && FiltredProductsListAll.length > 0) { return FiltredProductsListAll; }
    else return productsListAll;
}

function GetProductByPage(curentPage, items) {

    var countIndex = 12;
    var listPaging = [];

    for (let i = curentPage * countIndex - countIndex; i < curentPage * countIndex; i++) {
        let product = items[i];
        if (!product) {
            continue;
        }
        else {
            listPaging.push(product);
        }
    }
    return listPaging;
}

function limitByrice(priceMinLocal, priceMaxLocal, link) {

    isShopByPrice = true;
    priceMin = priceMinLocal;
    priceMax = priceMaxLocal;

    var filtredProducts = [];
    var itemsList = "";

    productsListAll.forEach(function (product) {
        if (product.SalePrice > priceMin && product.SalePrice < priceMax) {
            filtredProducts.push(product);
            isFiltredProducts = true;
        }
    });


    if (isFiltredProducts) {
        filtredProducts.forEach(function (product) {
            itemsList += getProductHtmlElemrnt(product);
        });

        $(".productGrid").empty();
        $(".productGrid").append(itemsList);

        FiltredProductsListAll = filtredProducts;

        CustomFilds = AllFiltres(category.CollorsCount);
        addFilterList(CustomFilds);
        filterAll();
        isFiltredProducts = false;
    }
    else {
        $(".productGrid").empty();
        $("#filterApp").remove();
    }


    var curr = link.textContent;
    var elem = document.querySelectorAll('.navList');
    for (var i = 0; i < elem[0].children.length; i++) {
        if (elem[0].children[i].children[0].textContent === curr) {
            elem[0].children[i].children[0].className = 'navList-action is-active addItemToList';
        } else {
            elem[0].children[i].children[0].className = 'navList-action addItemToList';
        }
    }
}

var flagFillProductGridIsWorking = false;

function fillProductGrid(products)
{

	if(!NeedToCallfillProductGrid) return;

        $('ul.productGrid').html("");
	 $(".productGrid").empty();

var prodoctListSkuString = "";
var prodoctListIDString = "";


for (var product of products) {

     if(product.Sku != "")
     {	
     		prodoctListSkuString = prodoctListSkuString + "\"" + product.Sku+ "\","
     }else
	{
		prodoctListSkuString = prodoctListSkuString + "\"" +   encodeURI(product.Name)+ "\","
	}
	    
prodoctListIDString  = prodoctListIDString + "\"" + product.ID+ "\","
}
var prodoctListSkuStringOriginal = prodoctListSkuString + "";
LoadProductsCardsFromSite(products, prodoctListIDString, prodoctListSkuString, 1);

/*
var cntOfRequestRepeat = 10;
var cntOfAddedProducts = 0;
for(var i=1; i<cntOfRequestRepeat; i++){



 var url = "https://hiltonfurnitureandmattress.com/search.php?page=" + i + "&search_query="+ prodoctListSkuString +"&ignore=true&arg=undefined&pageCount=1&sort=" + curentSorting;
console.log(url);      
 $.get(url, function (data) {

                var html = "";    
                parser = new DOMParser();
                doc = parser.parseFromString(data, "text/html");
                prodview = doc.querySelectorAll('li.product');
        var pagingLinks = doc.querySelectorAll('a.pagination-link');
        var pagingCnt = 0;
        if(pagingLinks!=null && pagingLinks.length!=null){
            pagingCnt = pagingLinks.length;
        }
        console.log("pagingCnt ->" + pagingCnt);
                if(prodview.length> 0)
                {
            for (var liProduct of prodview) {
            for (var product of products) {
                 if($('ul.productGrid')[0].childNodes.length < products.length && liProduct.innerHTML.indexOf(product.ID) > 0 && $('ul.productGrid').html().indexOf(product.ID) <= 0 && html.indexOf(product.ID) <= 0 )
                {
                    $('ul.productGrid').append(liProduct.outerHTML); 
		    cntOfAddedProducts++;			
                }
                else
                {
                   var sku = product.Sku;
                   var id = product.ID;
                }
                     }
                 }
                   
                }  
       
    

        	if(pagingCnt ==0){
	             cntOfRequestRepeat = 0;
        	    return;
	        }	
		if(cntOfAddedProducts >= 12){
	             cntOfRequestRepeat = 0;
        	    return;
	        }	
		
        });

}
*/

}

function LoadProductsCardsFromSite(products, prodoctListIDString , prodoctListSkuString, pageNumber){
	
console.log("LoadProductsCardsFromSite -> prodoctListIDString=" + prodoctListIDString + " pageNumber=" + pageNumber);      
   
        
	var url = "https://" + base_url + "/search.php?page=" + pageNumber + "&search_query="+ prodoctListSkuString+"&ignore=true&arg=undefined&pageCount=1&sort=" + curentSorting;

	console.log(url);      
	
	 $.get(url, function (data) {

                parser = new DOMParser();
                doc = parser.parseFromString(data, "text/html");
                prodview = doc.querySelectorAll('li.product');
                if(prodview.length> 0)
                {
        	    for (var liProduct of prodview) {
	           	 for (var product of products) {
        	        	var strID = "id=\"" + product.ID + "\"";
        	        	 if(liProduct.innerHTML.indexOf(strID) > 0 && $('ul.productGrid').html().indexOf(strID) <= 0)
	                	{
				    var li = liProduct.outerHTML.replace("gb-animate-me", "")	
 			            //var li = liProduct.outerHTML//.replace("gb-animate-me", "")	


		                    $('ul.productGrid').append(li); 
				    prodoctListIDString = prodoctListIDString .replace("\"" + product.ID+ "\",", "");
		                }
                	   }

	            }


		    if(prodoctListIDString !=""){
			pageNumber = pageNumber + 1; 	
			LoadProductsCardsFromSite(products, prodoctListIDString , prodoctListSkuString, pageNumber);
		    }                   
                }  
		
        });

}

function generatePriceLimitation() {

    var elem = document.querySelectorAll('.navList');
    var li = "";

    for (var i = 0; i < elem[0].children.length; i++) {

        var link = elem[0].children[i].children[0];

        var firstIndex = link.textContent.indexOf(": $");
        var lastIndex = link.textContent.lastIndexOf(".");

        var price1 = link.textContent.substring(firstIndex + 2, lastIndex + 3);

        var arrayOfStrings = price1.split(" - ");

        priceMin = arrayOfStrings[0].replace(",", "").replace(".00", "").replace("$", "");
        priceMax = arrayOfStrings[1].replace(",", "").replace(".00", "").replace("$", "");

        li += "<li class=\"navList-item\">" +
            "<a class=\"navList-action addItemToList\" onclick=\"limitByrice(" + priceMin + "," + priceMax + "," + "this)\"> " + link.textContent + "</a>" +
            "<span class=\"price-filter-message aria-description--hidden\">The filter has been applied</span>" +
            "</li>";
    }

    $(".navList").empty();
    $(".navList").append(li);
}
/*
function filterAll() {
    sortFunc(curentSorting);
    check(1);
}*/

function getProductHtmlElemrnt222(product) {


    var isInstockStr = "";
    if (product.CustomField != undefined) {
        product.CustomField.forEach(function (field) {
            if (field.Name == "Stock" && field.Value == "In Stock") {
                isInstockStr = "</br > <span id=\"stockBadge\" style=\"background-color:red; color:white; padding:2px;\">In Stock</span>";
            }
        });
    }

    var salePrice = "" + product.SalePrice;

    if (product.SalePriceStr != undefined && salePrice == 0) {

        if (base_url.indexOf("brakenridgefurnitureco") >= 0) {
            salePrice = "See Store for Pricing and Availability";
        }
        else if (base_url.indexOf("starfinefurniture") >= 0 || base_url.indexOf("jakesfurnishings") >= 0) {
            salePrice = "Call for Pricing";
            product.RetailPriceStr = "";
            product.PriceStr = "";
        }

    }
    else if (product.SalePriceStr != undefined) {
        salePrice = "$" + product.SalePriceStr;
    }

    try {

        salePrice = salePrice.replaceAll("$$", "$");
    }
    catch (error) {

    }


    var brand = product.BrandName;


    if (brand == "Direct Express by Ashley") {
        brand = "<img src='https://" + base_url + ".com/content/OrangeFilters/img/brand-logo-direct-express-cropped.jpg'>";
    }

    var htmlProduct = resourceContent.replaceAll("{{href}}", "https://" + base_url + ".com" + product.DetailsUrl);
    htmlProduct = htmlProduct.replaceAll("{{image}}", product.Image);
    htmlProduct = htmlProduct.replaceAll("{{id}}", product.ID);
    htmlProduct = htmlProduct.replaceAll("{name}", product.Name);
    htmlProduct = htmlProduct.replaceAll('{price}', product.PriceStr);
    htmlProduct = htmlProduct.replaceAll('{monthlyprice}', product.MonthlyPrice);
    htmlProduct = htmlProduct.replaceAll('{retailprice}', product.RetailPriceStr);
    htmlProduct = htmlProduct.replaceAll('{sku}', product.Sku);
    htmlProduct = htmlProduct.replaceAll('{saleprice}', salePrice);

    var dataamount = salePrice.replaceAll(".", "");
    htmlProduct = htmlProduct.replaceAll('{dataamount}', dataamount.replaceAll("$", ""));

    htmlProduct = htmlProduct.replaceAll('{{baseurl}}', base_url);
    htmlProduct = htmlProduct.replaceAll('{{category}}', brand);
    htmlProduct = htmlProduct.replaceAll('{isInstockStr}', isInstockStr);


    if (product.MaxPriceStr != null) {
        htmlProduct = htmlProduct.replaceAll('{normaldivprice}', "style='display: none !important;'");
        htmlProduct = htmlProduct.replaceAll('{rangedivprice}', "");
        htmlProduct = htmlProduct.replaceAll('{{maxpricestr}}', product.MaxPriceStr);
        htmlProduct = htmlProduct.replaceAll('{{minpricestr}}', product.MinPriceStr);
    }
    else {
        htmlProduct = htmlProduct.replaceAll('{normaldivprice}', "");
        htmlProduct = htmlProduct.replaceAll('{rangedivprice}', "style='display: none !important;'");
    }

    htmlProduct = customCompletesuitefurnitureProduct(product, htmlProduct);
    htmlProduct = customBNBProduct(product, htmlProduct);

    return htmlProduct;
}

function getProductHtmlElemrnt(product) {


    var isInstockStr = "";
    if (product.CustomField != undefined) {
        product.CustomField.forEach(function (field) {
            if (field.Name == "Stock" && field.Value == "In Stock") {
                isInstockStr = "</br > <span id=\"stockBadge\" style=\"background-color:red; color:white; padding:2px;\">In Stock</span>";
            }
        });
    }

    var salePrice = "" + product.SalePrice;

    if (product.SalePriceStr != undefined && salePrice == 0) {

        if (base_url.indexOf("brakenridgefurnitureco") >= 0) {
            salePrice = "See Store for Pricing and Availability";
        }
        else if (base_url.indexOf("starfinefurniture") >= 0 || base_url.indexOf("jakesfurnishings") >= 0) {
            salePrice = "Call for Pricing";
            product.RetailPriceStr = "";
            product.PriceStr = "";
        }

    }
    else if (product.SalePriceStr != undefined) {
        salePrice = "$" + product.SalePriceStr;
    }

    try {

        salePrice = salePrice.replaceAll("$$", "$");
    }
    catch (error) {

    }


    var brand = product.BrandName;


    if (brand == "Direct Express by Ashley") {
        brand = "<img src='https://" + base_url + ".com/content/OrangeFilters/img/brand-logo-direct-express-cropped.jpg'>";
    }

    var htmlProduct = resourceContent.replaceAll("{{href}}", "https://" + base_url + ".com" + product.DetailsUrl);
    htmlProduct = htmlProduct.replaceAll("{{image}}", product.Image);
    htmlProduct = htmlProduct.replaceAll("{{id}}", product.ID);
    htmlProduct = htmlProduct.replaceAll("{name}", product.Name);
    htmlProduct = htmlProduct.replaceAll('{price}', product.PriceStr);
    htmlProduct = htmlProduct.replaceAll('{monthlyprice}', product.MonthlyPrice);
    htmlProduct = htmlProduct.replaceAll('{retailprice}', product.RetailPriceStr);
    htmlProduct = htmlProduct.replaceAll('{sku}', product.Sku);
    htmlProduct = htmlProduct.replaceAll('{saleprice}', salePrice);

    var dataamount = salePrice.replaceAll(".", "");
    htmlProduct = htmlProduct.replaceAll('{dataamount}', dataamount.replaceAll("$", ""));

    htmlProduct = htmlProduct.replaceAll('{{baseurl}}', base_url);
    htmlProduct = htmlProduct.replaceAll('{{category}}', brand);
    htmlProduct = htmlProduct.replaceAll('{isInstockStr}', isInstockStr);


    if (product.MaxPriceStr != null) {
        htmlProduct = htmlProduct.replaceAll('{normaldivprice}', "style='display: none !important;'");
        htmlProduct = htmlProduct.replaceAll('{rangedivprice}', "");
        htmlProduct = htmlProduct.replaceAll('{{maxpricestr}}', product.MaxPriceStr);
        htmlProduct = htmlProduct.replaceAll('{{minpricestr}}', product.MinPriceStr);
    }
    else {
        htmlProduct = htmlProduct.replaceAll('{normaldivprice}', "");
        htmlProduct = htmlProduct.replaceAll('{rangedivprice}', "style='display: none !important;'");
    }

    htmlProduct = customCompletesuitefurnitureProduct(product, htmlProduct);
    htmlProduct = customBNBProduct(product, htmlProduct);

    return htmlProduct;
}


function modalFilterClick(event) {


     event.preventDefault();
    var filterName = $(event.target).data('id');
    var filterTypeId = $(event.target).data('filtertypeid');
    var i = $(event.target).data('customfieldid');

    if(CurrentFilters[filterTypeId] == undefined) return;	
    if(CurrentFilters[filterTypeId].CustomFieldName == undefined) return;	

    var tmpHTML = "<input type=\"checkbox\" checked class=\"" + CurrentFilters[filterTypeId].CustomFieldName +
        "\" id =\"scales\" name=\"" + filterName +
        "\" onClick=\"filterAll(this)\" style=\"padding-right:10px;\"><label  for=\"scales\"\">" + " " +
        filterName + "(" + CurrentFilters[filterTypeId].CastomFields[i].ProductInventoryListAll.length + ")</label></br>";


     var id = "#filterApp" + CurrentFilters[filterTypeId].CustomFieldName.replaceAll(' ', '');
    $(id).append(tmpHTML);

    var checkboxes = document.getElementsByClassName(CurrentFilters[filterTypeId].CustomFieldName);
    var checkbox = checkboxes[checkboxes.length - 1];
    filterAll(checkbox);

    $('.modal-login').removeClass('open');
    $('.form-input').val('');
    setTimeout(function () {
        $(".modal-login").css('display', 'none');
    }, 50);

    return false;
}


function customCompletesuitefurnitureProduct(product, htmlProduct) {
    var html = htmlProduct;
    product.CustomField.forEach(function (field) {
        if (field.Name == "Sale" && field.Value == "True") {
            html = html.replaceAll('{{saleimage}}', "/product_images/uploaded_images/badge-sale-a.png");
        }
        else if (field.Name == "Suite Deal" && field.Value == "True") {
            html = html.replaceAll('{{saleimage}}', "/product_images/uploaded_images/badge-suite-deal.png");
        }
        else if (field.Name == "Special Order" && field.Value == "True") {
            html = html.replaceAll('{{saleimage}}', "/product_images/uploaded_images/badge-special-order2.png");
        }
        else if (field.Name == "Leather" && field.Value == "True") {
            html = html.replaceAll('{{saleimage}}', "/product_images/uploaded_images/top-grain-leather.png");
        }
    });

    return html;
}

function customBNBProduct(product, htmlProduct) {
    var html = htmlProduct;

    var saleSpan = ""; 

    if (product.RetailPriceStr) {
        saleSpan = "<div class=\"sale-flag-side\"><span class=\"sale-text\">Sale</span></div>";
        html = html.replaceAll('{{styleSale}}', "block");
        html = html.replaceAll('{{styleNonSale}}', "none");
    }
    else {
        html = html.replaceAll('{{styleSale}}', "none");
        html = html.replaceAll('{{styleNonSale}}', "block");
    }

    html = html.replaceAll('{{saleimage}}', saleSpan);

    return html;
}

function readTextFile(file, callback) {
    var rawFile = new XMLHttpRequest();
    rawFile.open("GET", file, false);
    rawFile.onreadystatechange = function () {
        if (rawFile.readyState === 4) {
            if (rawFile.status === 200 || rawFile.status == 0) {
                var allText = rawFile.responseText;
                callback(allText);
            }
        }
    }
    rawFile.send(null);
}

function generateFiltersForModal(filterTypeId) {
    FillModalFilter(CurrentFilters[filterTypeId].CastomFields, filterTypeId);

    CurentFilterTypeId = filterTypeId;
}


function searchFilter(key) {
    var key = document.getElementById("modalSerch").value;
    var list = CurrentFilters[CurentFilterTypeId].CastomFields.filter(el => el.Name.toLowerCase().indexOf(key.toLowerCase()) >= 0);
    FillModalFilter(list, CurentFilterTypeId);
}

function FillModalFilter(listField, filterTypeId) {

    var modalUL = $("#modalUL");
    modalUL.empty();

    for (var i = 0; i < listField.length; i++) {
        var field = listField[i];
        if (field.ProductInventoryListAll.length > 0) {
            var isActiveStrt = " is-active";
            if (!field.IsChecked) { isActiveStrt = ""; }

            var name = field.Name;
/*
            if (filterTypeId == 0) {
                name  = field.Name.substring(1);
            }*/

	   if (name[0] == "1") {
                name  = name.substring(1);
            }


            var li = "<li class=\"navList-item\">" +
                "<a class=\"navList-action addItemToList" + isActiveStrt + "\" rel=\"nofollow\" data-customFieldID=\"" + i + "\" data-filterTypeId=\"" + filterTypeId + "\" data-id=\"" + field.Name + "\"  data-faceted-search-facet=\"\">" +
                name.replaceAll('/', '-') +
                "<span>(" + field.ProductInventoryListAll.length + ")</span> </a> </li>";

            modalUL.append(li);
        }
    }
}
