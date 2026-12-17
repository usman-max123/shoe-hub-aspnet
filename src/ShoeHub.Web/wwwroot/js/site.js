/* Shoe Hub - UI behaviour: theme, 3D hero, card tilt, reveal, quantity, toasts */
(function () {
  'use strict';
  var reduce = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  var finePointer = window.matchMedia && window.matchMedia('(pointer: fine)').matches;

  /* ---------- theme toggle (dark / light), remembered in the browser ---------- */
  var toggle = document.getElementById('themeToggle');
  if (toggle) {
    toggle.addEventListener('click', function () {
      var root = document.documentElement;
      var next = root.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
      root.setAttribute('data-bs-theme', next);
      try { localStorage.setItem('sh-theme', next); } catch (e) { }
    });
  }

  /* ---------- header shadow on scroll ---------- */
  var header = document.getElementById('siteHeader');
  if (header) {
    var onScroll = function () { header.classList.toggle('scrolled', window.scrollY > 8); };
    window.addEventListener('scroll', onScroll, { passive: true });
    onScroll();
  }

  /* ---------- reveal on scroll ---------- */
  var revealEls = document.querySelectorAll('.reveal');
  if ('IntersectionObserver' in window && !reduce) {
    var io = new IntersectionObserver(function (entries) {
      entries.forEach(function (e) {
        if (e.isIntersecting) { e.target.classList.add('in'); io.unobserve(e.target); }
      });
    }, { threshold: 0.12, rootMargin: '0px 0px -40px 0px' });
    revealEls.forEach(function (el, i) {
      el.style.transitionDelay = Math.min(i % 6, 5) * 70 + 'ms';
      io.observe(el);
    });
  } else {
    revealEls.forEach(function (el) { el.classList.add('in'); });
  }

  /* ---------- 3D tilt on cards ---------- */
  if (finePointer && !reduce) {
    document.querySelectorAll('[data-tilt]').forEach(function (card) {
      card.addEventListener('mousemove', function (e) {
        var r = card.getBoundingClientRect();
        var x = (e.clientX - r.left) / r.width;
        var y = (e.clientY - r.top) / r.height;
        card.classList.add('is-tilting');
        card.style.setProperty('--ry', ((x - 0.5) * 12).toFixed(2) + 'deg');
        card.style.setProperty('--rx', ((0.5 - y) * 10).toFixed(2) + 'deg');
        card.style.setProperty('--mx', (x * 100).toFixed(1) + '%');
        card.style.setProperty('--my', (y * 100).toFixed(1) + '%');
      });
      card.addEventListener('mouseleave', function () {
        card.classList.remove('is-tilting');
        card.style.setProperty('--rx', '0deg');
        card.style.setProperty('--ry', '0deg');
      });
    });
  }

  /* ---------- hero: mouse parallax with depth ---------- */
  var stage = document.getElementById('heroStage');
  if (stage && finePointer && !reduce) {
    var items = stage.querySelectorAll('.stage-item');
    var area = stage.closest('.hero') || stage;
    area.addEventListener('mousemove', function (e) {
      var r = stage.getBoundingClientRect();
      var cx = r.left + r.width / 2, cy = r.top + r.height / 2;
      var dx = Math.max(-1, Math.min(1, (e.clientX - cx) / (window.innerWidth / 2)));
      var dy = Math.max(-1, Math.min(1, (e.clientY - cy) / (window.innerHeight / 2)));
      items.forEach(function (it) {
        var d = parseFloat(it.getAttribute('data-depth') || '1');
        var img = it.querySelector('img');
        if (!img) return;
        img.style.transform =
          'translate3d(' + (dx * 26 * d).toFixed(1) + 'px,' + (dy * 18 * d).toFixed(1) + 'px,' + (60 * d) + 'px) ' +
          'rotateY(' + (dx * 16 * d).toFixed(1) + 'deg) rotateX(' + (-dy * 12 * d).toFixed(1) + 'deg)';
      });
    });
    area.addEventListener('mouseleave', function () {
      items.forEach(function (it) { var img = it.querySelector('img'); if (img) img.style.transform = ''; });
    });
  }

  /* ---------- quantity steppers (+ / -) ---------- */
  document.querySelectorAll('.qty').forEach(function (q) {
    var input = q.querySelector('input[type=number]');
    if (!input) return;
    q.querySelectorAll('button[data-step]').forEach(function (b) {
      b.addEventListener('click', function () {
        var step = parseInt(b.getAttribute('data-step'), 10);
        var min = parseInt(input.min || '1', 10);
        var max = input.max ? parseInt(input.max, 10) : 9999;
        var v = (parseInt(input.value, 10) || min) + step;
        input.value = Math.max(min, Math.min(max, v));
        if (input.hasAttribute('data-autosubmit') && input.form) input.form.submit();
      });
    });
    if (input.hasAttribute('data-autosubmit')) {
      input.addEventListener('change', function () { if (input.form) input.form.submit(); });
    }
  });

  /* ---------- show / hide password ---------- */
  document.querySelectorAll('.pw-toggle').forEach(function (btn) {
    btn.addEventListener('click', function () {
      var input = btn.parentElement.querySelector('input');
      if (!input) return;
      var show = input.type === 'password';
      input.type = show ? 'text' : 'password';
      btn.innerHTML = show ? '<i class="fa-solid fa-eye-slash"></i>' : '<i class="fa-solid fa-eye"></i>';
    });
  });

  /* ---------- toasts: auto hide + close button ---------- */
  document.querySelectorAll('.toast-card').forEach(function (t) {
    var close = function () { t.classList.add('hide'); setTimeout(function () { t.remove(); }, 400); };
    var btn = t.querySelector('.toast-close');
    if (btn) btn.addEventListener('click', close);
    setTimeout(close, t.classList.contains('error') ? 8000 : 4500);
  });

  /* ---------- admin: mobile sidebar + image preview ---------- */
  var side = document.getElementById('adminSide');
  var sideToggle = document.getElementById('sideToggle');
  if (side && sideToggle) {
    sideToggle.addEventListener('click', function () { side.classList.toggle('open'); });
    document.addEventListener('click', function (e) {
      if (side.classList.contains('open') && !side.contains(e.target) && e.target !== sideToggle && !sideToggle.contains(e.target)) side.classList.remove('open');
    });
  }
  var imgInput = document.getElementById('imgInput');
  var imgPreview = document.getElementById('imgPreview');
  if (imgInput && imgPreview) {
    imgInput.addEventListener('change', function () {
      var f = imgInput.files && imgInput.files[0];
      if (!f) return;
      imgPreview.src = URL.createObjectURL(f);
      imgPreview.classList.remove('d-none');
    });
  }
})();
