// The video with its chapters. The player of YouTube loads only after a click, so a page asks YouTube for nothing before that.
const chapters = [
  ['The history', '2:10', [
    [0, 'Can this user delete this invoice?'],
    [18, 'Attempt 1: a list (2015)'],
    [37, 'Attempt 2: a class (2015)'],
    [69, 'Attempt 3: one line (2019)'],
    [89, 'TypeAuth is born (2021)'],
  ]],
  ['The library', '4:00', [
    [130, 'What TypeAuth is'],
    [140, 'The action tree'],
    [156, 'The access tree'],
    [187, 'Action types'],
    [221, 'Where the trees come from'],
    [240, 'Several roles for one user'],
    [261, 'Data level access: which rows?'],
    [299, 'Filter a whole list'],
    [315, 'Protect the server'],
    [330, 'Blazor and JavaScript'],
    [346, 'The setup screen'],
  ]],
];

const time = (seconds) => `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}`;

for (const host of document.querySelectorAll('.ta-video[data-video]')) {
  const { video, title } = host.dataset;
  host.innerHTML = `
    <div class="ta-video__frame">
      <div class="ta-cover" aria-hidden="true">
        <div class="ta-cover__window">
          <div class="ta-cover__head"><i></i><i></i><i></i>shop</div>
          <div class="ta-cover__title">Invoice 1042</div>
          <div class="ta-cover__facts"><span>Customer</span><span>Omar</span><span>Items</span><span>3</span><span>Status</span><span>Paid</span></div>
          <div class="ta-cover__delete">Delete</div>
          <svg viewBox="0 0 24 32"><path d="M2 2v24l6-5.500 4.500 9 5-2.500-4.500-8.500 8.500-.500z" fill="#fff" stroke="#111" stroke-width="2.200" stroke-linejoin="round"/></svg>
        </div>
        <p>Can this user delete this invoice?</p>
      </div>
      <button type="button" class="ta-video__play" aria-label="Play the video: ${title}, 6 minutes and 10 seconds">
        <span><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M7 4.500v15a1 1 0 0 0 1.500.870l12.500-7.500a1 1 0 0 0 0-1.740L8.500 3.630A1 1 0 0 0 7 4.500z"/></svg>Play · 6:10</span>
      </button>
    </div>
    <div class="ta-video__list">${chapters.map(([name, length, items]) => `
      <h3>${name}<small>${length} minutes</small></h3>
      ${items.map(([start, text]) => `<button type="button" data-start="${start}"><time>${time(start)}</time>${text}</button>`).join('')}`).join('')}
    </div>
    <p class="ta-video__note">A click on play loads the video from YouTube. <a href="https://youtu.be/${video}">Watch it on YouTube</a>.</p>`;

  const play = (start) => {
    const frame = document.createElement('iframe');
    frame.src = `https://www.youtube-nocookie.com/embed/${video}?autoplay=1&rel=0&start=${start}`;
    frame.title = title;
    frame.allow = 'autoplay; encrypted-media; picture-in-picture; fullscreen';
    frame.allowFullscreen = true;
    frame.referrerPolicy = 'strict-origin-when-cross-origin';
    host.querySelector('.ta-video__frame').replaceChildren(frame);
  };

  host.addEventListener('click', (event) => {
    const button = event.target.closest('button');
    if (!button) return;
    const start = Number(button.dataset.start ?? 0);
    for (const item of host.querySelectorAll('[data-start]')) item.setAttribute('aria-current', String(Number(item.dataset.start) === start));
    play(start);
  });
}
