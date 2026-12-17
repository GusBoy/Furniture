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
        console.log(salePrice);
        var finTerm;
        var brand = $(this).parentsUntil('article.card').find('p.card-text[data-test-info-type="brandName"]').text();
        var prodName = $(this).parentsUntil('article.card').find('h3.card-title').text().toUpperCase();
        console.log(brand + ' ' + prodName);
        if (brand.includes('Tempur Pedic') && prodName.includes('MATTRESS')) {
            //format for financing for > 499.98
            finTerm = 60;
            var instPrice = (salePrice / finTerm).toFixed(2);
            console.log('(fin for > Tempur Pedic) retPrice: ' + retPrice + '; salePrice: ' + salePrice + '; instPrice: ' + instPrice + '; finTerm: ' + finTerm);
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
            console.log('(fin for > 1998.99) retPrice: ' + retPrice + '; salePrice: ' + salePrice + '; instPrice: ' + instPrice + '; finTerm: ' + finTerm);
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
            console.log('(fin for > 498.99) retPrice: ' + retPrice + '; salePrice: ' + salePrice + '; instPrice: ' + instPrice + '; finTerm: ' + finTerm);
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
            console.log('(fin for > 298.99) retPrice: ' + retPrice + '; salePrice: ' + salePrice + '; instPrice: ' + instPrice + '; finTerm: ' + finTerm);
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