var category;
var productGridGlobal;
var CurentCollorsCount = [];
var AllCollorsFiltres = [];
var productsListAll = [];
var FiltredProductsListAll = [];
var countIndex = 12;
var priceMin = -1;
var priceMax = -1;
var isFiltredProducts = false;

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

function addFilterList(filter) {

 /*   $.ajax({
        url: "https://localhost:44371/HOME/GetColorFilter/",
        type: "POST",
        dataType: "json",
        data: { id: "" },
        success: function (result) {

            if (result == "true") {*/
                $("#filterApp").remove();
                var tmpHTML = $(".page-sidebar").html();
                tmpHTML += "<div id=\"filterApp\"><h1><label>Color</label></h1>";

                for (let i = 0; i < filter.length; i++) {

                    var isCheched = false;
                    AllCollorsFiltres.forEach(function (filterColor) {
                        if (filter[i].ColorName == filterColor.ColorName && filterColor.IsChecked)
                            isCheched = true;
                    });

                    var checkedStr = "";
                    if (isCheched) checkedStr = "checked";

                    if (filter[i].Count > 0 || isCheched) {
                        tmpHTML += "<input type=\"checkbox\" " + checkedStr + " class=\"colors\" id =\"scales\" name=\"" + filter[i].ColorName + "\" onClick=\"checkFilter(this)\" style=\"padding-right:10px;\"><label  for=\"scales\"\">" + " " + filter[i].ColorName + "(" + filter[i].Count + ")</label></br>";
                    }
                }

                tmpHTML += "</div>";               
                $(".page-sidebar").html(tmpHTML);

    /*    }
            else {
                $("#filterApp").empty();
            }
        },
        error: function () {
            //  console.log("error");
        }
    });*/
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
        
        //localFilter[i].Count = productInventoryListAll.length;
       // localFilter[i].ProductInventoryListAll = productInventoryListAll;

      //  tmpHTML += "<input type=\"checkbox\" class=\"colors\" id =\"scales\" name=\"" + filter[i].ColorName + "\" onClick=\"checkFilter(this)\" style=\"padding-right:10px;\"><label  for=\"scales\"\">" + " " + filter[i].ColorName + "(" + filter[i].Count + ")</label></br>";
    }

    return filterFilterLocal;
}

function checkFilter(sorting) {

    var objects = document.getElementsByClassName("colors");
    var itemsList = "";

    var checkedFilters = ""
    FiltredProductsListAll = [];

    var isChecked = false;
    for (var obj of objects) {
        for (let i = 0; i < CurentCollorsCount.length; i++) { // выведет 0, затем 1, затем 2

            var colorName = CurentCollorsCount[i].ColorName
            if (obj.checked && colorName == obj.name) {
                checkedFilters += colorName + ";";
                
                AllCollorsFiltres.forEach(function (filter) {
                    if (filter.ColorName == colorName) {
                        filter.IsChecked = true;
                    }
                });

                for (var product of CurentCollorsCount[i].ProductInventoryListAll) {
                 // itemsList += getProductHtmlElemrnt(product);
                    FiltredProductsListAll.push(product);
                }

                isChecked = true;
            }
        }
    }

    sessionStorage.setItem('checkedFilters', checkedFilters)

    if (isChecked) {
       
     // $(".productGrid").empty();
     // $(".productGrid").append(itemsList);
        sortFunc(curentSorting);
        check(1);
      //pagination(FiltredProductsListAll, 1)
    }
    else {
        $(".productGrid").empty();
        $(".productGrid").append(productGridGlobal);
        pagination(productsListAll, 1)
    }
}

GetProducts.prototype.help = function () {
    //objects of type Meeseeks will be able to use this function
    console.log("Look at me.");
};

function GetProducts(depattament, productGrid, sorting) {
    // depattament = "Bedroom-Bedroom Sets-King"
    productGridGlobal = productGrid

    $.ajax({
        url: "https://localhost:44371/HOME/GetColorsAndProductsByCtygory/",
        type: "GET",
        dataType: "json",
        data: { id: depattament },
        success: function (products) {
            SetAllProducts(products);
            productsList = products;
            category = products;
            CurentCollorsCount = category.CollorsCount;

            FactoryAllCollorsFiltres();

            checkFilter(sorting);
            addFilterList(category.CollorsCount);
            let listPaging = GetProductByPage(1);

            itemsList = "";
            listPaging.forEach(function (product) {
                itemsList += getProductHtmlElemrnt(product);
            });

            pagination(productsListAll, 1);
            $(".productGrid").empty();
            $(".productGrid").append(itemsList);          
        },
        error: function () {
            //  console.log("error");
        }
    });
}

function FactoryAllCollorsFiltres() {    

    category.CollorsCount.forEach(function (filter) {
        AllCollorsFiltres.push(new FilterColor(filter.ProductInventoryListAll, filter.ColorName, filter.Count, false));
    });
}

function SetAllProducts(colorsWithProducts) {
    productsListAll = [];

    colorsWithProducts.CollorsCount.forEach(async (color) => {
        color.ProductInventoryListAll.forEach(async (product) => {
            productsListAll.push(product);
        });
    });
}

function GetAllProducts(colorsWithProducts) {

    ratings.forEach(async (rating) => {
  sum = await sumFunction(sum, rating);
});
}

function filter() {
    readTextFile("/filter/produts.json", function (text) {
        //   alert(text)
        var data = JSON.parse(text);

        //  $(".productGrid").empty();
        var itemsList = "";
        var pathArray = window.location.pathname.split('/');

        for (let i = 0; i < data.length; i++) { // выведет 0, затем 1, затем 2*/

            if (data[i].CategoryName == "Bedroom-Bedroom Sets-Call King") {
                category = data[i];
                addFilterList(category.CollorsCount)
                //alert(c);
                break;
            }
            //HomeAccents/Lighting / FloorLamps
            //  alert(data[i].CategoryName);
            // itemsList += getProductHtmlElemrnt(products[i]);
        }
    });
}

function pagination(items, curentPadeOndex) {

    var pageIndex = Math.ceil(items.length / 12);

    $(".pagination").empty();

    var top = "<ul class=\"pagination-list\">";

    var indexHtml = "";
    let indexI = 0;

    for (let i = 0; i < pageIndex; i++) {

        indexI = i + 1;

        var classString = "class=\"pagination-item\" data-pagination-current-page-link";
        if (indexI == curentPadeOndex) {
            indexHtml += "<li class=\"pagination-item pagination-item--current\"><a class=\"pagination-link\" onclick='return check(" + indexI + ")' href=\"/Bedroom/BedroomSets/CalKing/?sort=featured&amp;page=1\" data-faceted-search-facet=\"\" aria-current=\"page\" data-pagination-current-page-link=\"\" aria-label=\"Page " + indexI + " of 6\">" + indexI + "</a></li>";
        }
        else
        {
            indexHtml += "<li " + classString + " >" +

                "<a class=\"pagination-link\" onclick='return check(" + indexI + ")' href=\"https://orange5.mybigcommerce.com/Bedroom/BedroomSets/CalKing/?sort=featured&amp;page=1\" data-faceted-search-facet=\"\" aria-current=\"page\" data-pagination-current-page-link=\"\" aria-label=\"Page " + indexI + " of 6\">" +
                indexI.toString() + "</a></li>";
        }
    }
   
    var nextIndex = curentPadeOndex + 1;

    if (nextIndex > pageIndex) {
        nextIndex = pageIndex;
    }

    var bottom = "<li class=\"pagination-item pagination-item--next\">" +
        "<a class=\"pagination-link\" onclick='return check(" + nextIndex + ")' href=\"https://orange5.mybigcommerce.com/Bedroom/BedroomSets/CalKing/?sort=featured&amp;page=2\" data-faceted-search-facet=\"\" aria-label=\"Next\">" +
        "Next" +
        "<i class=\"icon\" aria-hidden=\"true\">" +
        "<svg><use xmlns:xlink=\"http://www.w3.org/1999/xlink\" xlink:href=\"#icon-chevron-right\"></use></svg>" +
        "</i></a> </li>" +
        "</ul>";

    $(".pagination").append(top + indexHtml + bottom);
}

function check(curentPage) {

    pagination(GetProducts2(), curentPage);

    let listPaging = GetProductByPage(curentPage);

    itemsList = "";
    listPaging.forEach(function (product) {
        itemsList += getProductHtmlElemrnt(product);
    });
   
    $(".productGrid").empty();
    $(".productGrid").append(itemsList);
    return false;
}

var Sorting = ""
var curentSorting = ""

function sortChange(select) {
    window.history.replaceState(null, null, "?arg=" + select.value);

    //  alert(select.value)
    //    alert(productsList);

    curentSorting = select.value;
    sortFunc(curentSorting);
    check(1);
}

function sortFunc(sortStr) {

    var itemsList = "";
    if (sortStr == "alphaasc") {
        FiltredProductsListAll.sort((a, b) => a.Name > b.Name ? 1 : -1);
    }
    else if (sortStr == "alphadesc") {
        FiltredProductsListAll.sort((a, b) => a.Name < b.Name ? 1 : -1);
    }

    FiltredProductsListAll.forEach(function (product) {
        itemsList += getProductHtmlElemrnt(product);
    });

    $(".productGrid").empty();
    $(".productGrid").append(itemsList);
}

function GetProducts2() {

    if (FiltredProductsListAll.length > 0)
        { return FiltredProductsListAll; }
    else return productsListAll;
}

function GetProductByPage(curentPage) {

    var items = GetProducts2();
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

function limitByrice(priceMinLocal, priceMaxLocal,link) {

    isShopByPrice = true;
    priceMin = priceMinLocal;
    priceMax = priceMaxLocal;

    var filtredProducts = [];
    var itemsList = "";

   /* var firstIndex = link.textContent.indexOf(": $");
    var lastIndex = link.textContent.lastIndexOf(".");

    var price1 = link.textContent.substring(firstIndex + 2, lastIndex + 3);

    var arrayOfStrings = price1.split(" - ");

    var priceMin = arrayOfStrings[0].replace(",", "").replace(".00", "").replace("$", "");
    var priceMax = arrayOfStrings[1].replace(",", "").replace(".00", "").replace("$", "");*/

    productsListAll.forEach(function (product) {
        if (product.Price > priceMin && product.Price < priceMax) {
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

        CurentCollorsCount = AllFiltres(category.CollorsCount);
        addFilterList(CurentCollorsCount);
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
            elem[0].children[i].children[0].className = 'navList-action is-active';
        } else {
            elem[0].children[i].children[0].className = 'navList-action';
        }
    }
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

     /*   li += "<li class=\"navList-item\">" +
            "<a class=\"navList-action\" href=\"https://orange5.mybigcommerce.com/Bedroom/BedroomSets/CalKing/?price_min=1772&amp;price_max=2764&amp;sort=featured\">" +
                "Price range: $0.00 - $1,772.00" +
                "</a>" +
                "<span class=\"price-filter-message aria-description--hidden\">The filter has been applied</span>" +
                "</li>";*/

       li += "<li class=\"navList-item\">" +
           "<a class=\"navList-action\" onclick=\"limitByrice(" + priceMin + "," + priceMax + "," + "this)\"> " + link.textContent + "</a>" +
            "<span class=\"price-filter-message aria-description--hidden\">The filter has been applied</span>" +
            "</li>";
       
    }

    $(".navList").empty();
    $(".navList").append(li);
}

function filterAll() {
    sortFunc(curentSorting);
    check(1);
}

function getProductHtmlElemrnt(product) {
    var htmlLi =
        "<li class=\"product\"><article class=\"card\" data-test=\"card-102037\">" +
        "<figure class=\"card-figure\">" +
        "<a href=\"https://orange5.mybigcommerce.com/ashley-gaddison-gray-black-bar-height-bar-stool-set-of-2/\" class=\"card-figure__link\" aria-label=\"" + product.Name + ", " + product.Price + "\" \"=\"\">" +
        "<div class=\"card-img-container\">" +
        "<img src=\"" + product.Image + "\" alt=\"" + product.Name + " title=\"" + product.Name + "\" data-sizes=\"auto\"  class=\"card-image lazyautosizes lazyloaded\" sizes=\"257px\">" +
        "</div></a>" +
        "<figcaption class=\"card-figcaption\">" +
        "<div class=\"card-figcaption-body\">" +
        "<button type=\"button\" class=\"button button--small card-figcaption-button quickview\" data-product-id=\"102037\">Quick view</button>" +
        "<label class=\"button button--small card-figcaption-button\" for=\"compare-102037\">" +
        "Compare <input type=\"checkbox\" name=\"products[]\" value=\"102037\" id=\"compare-102037\" data-compare-id=\"102037\"></label>" +
        "<a href=\"https://orange5.mybigcommerce.com/cart.php?action=add&amp;product_id=102037\" data-event-type=\"product-click\" data-button-type=\"add-cart\" class=\"button button--small card-figcaption-button\">Add to Cart</a>" +
        "<span class=\"product-status-message aria-description--hidden\">The item has been added</span>" +
        "</div>" +
        "</figcaption>" +
        "</figure>" +
        "<div class=\"card-body\">" +
        "<p class=\"card-text\" data-test-info-type=\"brandName\">Direct Express by Ashley</p>" +
        "<h3 class=\"card-title\">" +
        "<a aria-label=\"" + product.Name + ", " + product.Price + "\" href=\"https://orange5.mybigcommerce.com/ashley-gaddison-gray-black-bar-height-bar-stool-set-of-2/\">" +
        product.Name +
        "</a>" +
        "</h3>" +

        "<div class=\"card-text\" data-test-info-type=\"price\">" +
        "<div class=\"price-section price-section--withoutTax rrp-price--withoutTax\" style=\"display: none;\">" +
        "<span>MSRP:</span>" +
        "<span data-product-rrp-price-without-tax=\"\" class=\"price price--rrp\"></span>" +
        "</div>" +
        "<div class=\"price-section price-section--withoutTax non-sale-price--withoutTax\" style=\"display: none;\">" +
        "<span>Was:</span>" +
        "<span data-product-non-sale-price-without-tax=\"\" class=\"price price--non-sale\"></span>" +
        "</div>" +
        "<div class=\"price-section price-section--withoutTax\">" +
        "<span class=\"price-label\"></span><span class=\"price-now-label\" style=\"display: none;\">Now:</span>" +
        "<span data-product-price-without-tax=\"\" class=\"price price--withoutTax\">$" + product.Price + "</span>" +
        "</div>" +
        "</div>" +
        "</div>" +
        "</article>" +
        "</li>";

    return htmlLi;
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

