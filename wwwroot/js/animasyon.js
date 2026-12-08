// PT-App: kaydırınca beliren öğeler, sayaçlar, dönen kelime, menü gölgesi
(function () {
    "use strict";
    var hareketAz = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    // ---- Sayaç: 0'dan hedef sayıya say ----
    function say(el) {
        var hedef = parseInt(el.getAttribute("data-say"), 10) || 0;
        if (hareketAz || hedef === 0) { el.textContent = hedef; return; }
        var sure = 1200, bas = null;
        function adim(t) {
            if (!bas) bas = t;
            var oran = Math.min((t - bas) / sure, 1);
            el.textContent = Math.round(hedef * (1 - Math.pow(1 - oran, 3)));
            if (oran < 1) requestAnimationFrame(adim);
        }
        requestAnimationFrame(adim);
    }

    // ---- Kaydırınca belirme ----
    var ogeler = document.querySelectorAll("[data-reveal]");
    function goster(el) {
        el.classList.add("gorundu");
        el.querySelectorAll("[data-say]").forEach(say);
    }
    if (hareketAz || !("IntersectionObserver" in window)) {
        ogeler.forEach(goster);
    } else {
        var gozcu = new IntersectionObserver(function (girdiler) {
            girdiler.forEach(function (g) {
                if (g.isIntersecting) { goster(g.target); gozcu.unobserve(g.target); }
            });
        }, { threshold: 0.15, rootMargin: "0px 0px -40px 0px" });
        ogeler.forEach(function (el) { gozcu.observe(el); });
    }

    // ---- Dönen kelime (planla. / kaydet. / paylaş. ...) ----
    document.querySelectorAll("[data-donen]").forEach(function (el) {
        var kelimeler = el.getAttribute("data-donen").split("|");
        if (hareketAz || kelimeler.length < 2) return;
        var i = 0;
        setInterval(function () {
            el.classList.add("cik");
            setTimeout(function () {
                i = (i + 1) % kelimeler.length;
                el.textContent = kelimeler[i];
                el.classList.remove("cik");
                el.classList.add("gir");
                void el.offsetWidth;          // tarayıcıya konumu hatırlat
                el.classList.remove("gir");
            }, 450);
        }, 2400);
    });

    // ---- Menü: aşağı kayınca gölge ----
    var menu = document.querySelector(".ust-menu");
    if (menu) {
        var kontrol = function () { menu.classList.toggle("kaydirildi", window.scrollY > 8); };
        window.addEventListener("scroll", kontrol, { passive: true });
        kontrol();
    }
})();
