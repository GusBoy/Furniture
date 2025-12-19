<script type="text/javascript">
(function() {
    'use strict';
    
    // 1. Block XHR requests to product-attributes
    const originalOpen = XMLHttpRequest.prototype.open;
    const originalSend = XMLHttpRequest.prototype.send;
    
    XMLHttpRequest.prototype.open = function(method, url) {
        this._url = url;
        return originalOpen.apply(this, arguments);
    };
    
    XMLHttpRequest.prototype.send = function() {
        if (this._url && this._url.includes('/remote/v1/product-attributes')) {
            console.warn('BC product-attributes blocked:', this._url);
            // Return empty successful response
            setTimeout(() => {
                Object.defineProperty(this, 'readyState', { writable: true, value: 4 });
                Object.defineProperty(this, 'status', { writable: true, value: 200 });
                Object.defineProperty(this, 'responseText', { writable: true, value: '{}' });
                this.onreadystatechange && this.onreadystatechange();
            }, 0);
            return;
        }
        return originalSend.apply(this, arguments);
    };

    // 2. Block BC handlers on load
    if (window.stencilUtils) {
        const pd = window.stencilUtils.ProductDetails?.prototype;
        if (pd) {
            pd.optionChange = function() { 
                console.warn("BC optionChange blocked"); 
            };
            pd.productOptionsChanged = function() { 
                console.warn("BC productOptionsChanged blocked"); 
            };
        }
    }

  // 3. Your load function
window.WorkLoad = function(obj) {
    try {
        var $variant = $(obj);
        var sp = $('span.prodvar');
        var url = "";
        
        // Get name from data attribute, title, or text - in that order
        var NameProd = $variant.data('name') || 
                      $variant.attr('title') || 
                      $variant.text().trim();
        
        console.log('WorkLoad called for:', NameProd);
        
        for (var i = 0; i < sp.length; i++) {
            var el = $(sp[i]);
            var variantName = el.data('name');
            
            if (variantName == NameProd) {
                url = el.data('url');
                break;
            }
        }
        
        if (url == "") {
            console.warn('URL not found for:', NameProd);
            return;
        }
        
        console.log('Loading URL:', url);
        
        $.get("/" + url + "/", function(data) {
            var start = data.indexOf('<!--descbox-->');
            var end = data.indexOf('<!--/descbox-->');
            var desc = data.substring(start, end);
            
            if (desc != "" && desc != undefined) {
                // Update description
                $('div.descbox').html(desc);
                
                // Update title
                $('h1.productView-title').text(NameProd);
                
                var parser = new DOMParser();
                var doc = parser.parseFromString(data, "text/html");
                
                // Update product info
                var prodview = doc.querySelectorAll('dl.productView-info');
                if (prodview.length > 0) {
                    $('dl.productView-info').html(prodview[0].innerHTML);
                }
                
                // UPDATE PRICE - replace entire price section
                var priceContainer = doc.querySelector('.productView-price');
                if (priceContainer) {
                    $('.productView-price').html(priceContainer.innerHTML);
                    console.log('Price section updated');
                } else {
                    // Fallback: update individual price elements
                    var priceWithoutTax = doc.querySelector('.price--withoutTax');
                    if (priceWithoutTax) {
                        $('.price--withoutTax').text(priceWithoutTax.textContent);
                        console.log('Price without tax updated:', priceWithoutTax.textContent);
                    }
                    
                    var priceWithTax = doc.querySelector('.price--withTax');
                    if (priceWithTax) {
                        $('.price--withTax').text(priceWithTax.textContent);
                        console.log('Price with tax updated:', priceWithTax.textContent);
                    }
                }
                
                console.log('Content updated for:', NameProd);
            }
        }).fail(function(err) {
            console.error('Failed to load:', url, err);
        });
    } catch (exx) {
        console.error('WorkLoad error:', exx);
    }
};

    // 4. Wait for DOM and attach handlers
    $(document).ready(function() {
        
        // Intercept clicks on labels
        $(document).on('click', 'label.form-option', function(e) {
            var $label = $(this);
            var $variant = $label.find('span.form-option-variant');
            
            if ($variant.length > 0) {
                console.log('Variant clicked:', $variant.attr('title'));
                
                // Find the input by the label's "for" attribute
                var inputId = $label.attr('for');
                var $input = $('#' + inputId);
                
                if ($input.length > 0) {
                    // Check the radio input
                    $input.prop('checked', true);
                    
                    // Remove is-selected from all labels in this group
                    $label.closest('.form-field').find('label.form-option').removeClass('is-selected');
                    
                    // Add is-selected to this label
                    $label.addClass('is-selected');
                    
                    console.log('Input checked:', inputId);
                } else {
                    console.warn('Input not found for:', inputId);
                }
                
                // Call your custom load
                WorkLoad($variant);
                
                // Prevent BC from processing
                e.preventDefault();
                e.stopPropagation();
                e.stopImmediatePropagation();
                
                return false;
            }
        });
        
        // Also intercept direct input changes
        $(document).on('change', 'input[data-product-attribute-value]', function(e) {
            var $input = $(this);
            var inputId = $input.attr('id');
            var $label = $('label[for="' + inputId + '"]');
            var $variant = $label.find('span.form-option-variant');
            
            if ($variant.length > 0) {
                console.log('Input changed:', $variant.attr('title'));
                
                // Update selection state
                $label.closest('.form-field').find('label.form-option').removeClass('is-selected');
                $label.addClass('is-selected');
                
                WorkLoad($variant);
                
                e.preventDefault();
                e.stopPropagation();
                e.stopImmediatePropagation();
                
                return false;
            }
        });
        
        console.log('Custom variant handlers attached');
    });

})();
</script>