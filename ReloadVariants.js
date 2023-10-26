<script type="text/javascript">
    function WorkLoad(obj)
    {
      try {
        var self = obj;
    var sp = $('span.prodvar');
    var url = "";
    var NameProd = (self[0].title==undefined|| self[0].title=="")?self.text():self[0].title;
    for (i = 0; i < sp.length; i++) {
            var el = $(sp[i]);
    if (el.data('name') == NameProd) {
        url = el.data('url'); break;
            }
        }
    if(url=="")return;
    $.get("/" + url, function (data) {
        start = data.indexOf('<!--descbox-->');
    end = data.indexOf('<!--/descbox-->');
    desc = data.substring(start, end);
    if(desc!="" && desc!=undefined)
    {
        $('div.descbox').html(desc);
    $('h1.productView-title').text(NameProd);
    parser = new DOMParser();
    doc = parser.parseFromString(data, "text/html");
    prodview = doc.querySelectorAll('dl.productView-info');
				if(prodview.length>0)
    {
        $('dl.productView-info').html(prodview[0].innerHTML);
                }
            }
        });
    } catch (exx) { }
}
    $(document ).ready(function() {
        $('label.form-option').click(function () {
            WorkLoad($(this).children('span.form-option-variant'));
        });
});

</script>