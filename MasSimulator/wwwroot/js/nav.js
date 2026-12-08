// Views ke beech hash se switch. #about = Home page ka neeche wala About section.
const Nav = (() => {
  const VIEWS = ['home', 'simulator', 'calculator', 'records'];

  function show() {
    const hash = location.hash.replace('#', '');
    const isAbout = hash === 'about';
    let v = isAbout ? 'home' : hash;
    if (!VIEWS.includes(v)) v = 'home';
    VIEWS.forEach(n => { document.getElementById('view-' + n).hidden = (n !== v); });
    const active = isAbout ? 'about' : v;
    document.querySelectorAll('#nav a').forEach(a =>
      a.classList.toggle('active', a.dataset.view === active));
    // Hidden tab mein canvases ka size 0 hota hai, dobara draw karwao
    window.dispatchEvent(new Event('resize'));
    if (isAbout) document.getElementById('about').scrollIntoView();
    else window.scrollTo(0, 0);
  }

  function init() {
    window.addEventListener('hashchange', show);
    show();
  }

  return { init };
})();