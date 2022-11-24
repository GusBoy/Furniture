function WorkLoad(obj) {
    try {
        var self = obj;
        var sp = $('span.prodvar');
        var url = "";
        var NameProd = (self[0].title == undefined || self[0].title == "") ? self.text() : self[0].title;
        for (i = 0; i < sp.length; i++) {
            var el = $(sp[i]);
            if (el.data('name') == NameProd) {
                url = el.data('url'); break;
            }
        }
        if (url == "") return;
        $.get("/" + url, function (data) {
            start = data.indexOf('<!--des'+'cbox-->');
            end = data.indexOf('<!--/des'+'cbox-->');
            desc = data.substring(start, end);
            if (desc != "" && desc != undefined) {
                $('div.descbox').html(desc);
                $('h1.productView-title').text(NameProd);
            }

        });
    } catch (exx) { }
}

$('label.form-option').click(function () {
    WorkLoad($(this).children('span.form-option-variant'));
});