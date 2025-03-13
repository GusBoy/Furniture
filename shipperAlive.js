<script type="text/javascript">
    if(window.location.href.endsWith('/checkout'))
    {
    var d = new Date();
    var dStart = new Date(1970, 1, 1);
    var dateDifference = ((d.getTime() - dStart.getTime()) * 10);

    var fileref = document.createElement("link");
    fileref.rel = "stylesheet";
    fileref.type = "text/css";

    fileref.setAttribute('href','https://shipper.orange5.com/Content/alive.css?v='+dateDifference);
    document.getElementsByTagName("head")[0].appendChild(fileref)


    function refreshShipp(){
    const nativeInputValueSetter = Object.getOwnPropertyDescriptor(window.HTMLInputElement.prototype, 'value').set;
    const input = document.getElementById('addressLine1Input');
    nativeInputValueSetter.call(input, input.value+" ");
    const event = new Event('input', {bubbles: true });
    input.dispatchEvent(event);
    }



    const callbackShipper = function(mutationsList, observer) {
    for(let mutation of mutationsList) {
        if (mutation.type === 'childList') {
            if (mutation.addedNodes.length > 0) {
			
				for(i=0;i<mutation.addedNodes.length;i++)
    {
                    var el =  mutation.addedNodes[i];
    console.log('Добавлен новый элемент:',el);
    if(  mutation.addedNodes[i].className=="loading-skeleton" && el.children[0].className=="checkout-form")
    {
                        var btn = document.createElement("button");
    btn.classList.add("button", "button--tertiary", "button--tiny", "optimizedCheckout-buttonSecondary");
    btn.style.margin="10px 10px 10px 10px";
    btn.innerHTML="Try refresh shipping options";
    btn.addEventListener("click", refreshShipp);
							var checkoutShippingOptions = document.querySelector("#checkout-shipping-options > legend");
    checkoutShippingOptions.appendChild(btn);
					}
				}
            }
        }
    }
    };
    const observerShipper = new MutationObserver(callbackShipper);
    const configShipper = {attributes: false, childList: true, subtree: true };
    observerShipper.observe(document.body, configShipper);
        
    
}
</script>