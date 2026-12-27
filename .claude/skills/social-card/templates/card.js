// Fills a card from the URL, for example title.html?title=My%20post, then marks it ready to capture.
const params = new URLSearchParams(location.search);

const fill = async () => {
  const title = document.querySelector('[data-title]');
  if (title && params.has('title')) title.textContent = params.get('title');

  const image = document.querySelector('[data-image]');
  if (image) {
    image.src = params.get('image');
    // Throws if the image is missing, so the card never becomes ready and the render fails.
    await image.decode();
  }

  if (params.get('badge') === 'off') document.querySelector('.badge')?.remove();

  await document.fonts.load("700 92px 'JetBrains Mono'");
  await document.fonts.ready;

  const heading = document.querySelector('.heading');
  if (heading) {
    const h1 = heading.querySelector('h1');
    let size = parseFloat(getComputedStyle(h1).fontSize);
    while (size > 30 && (h1.scrollHeight > heading.clientHeight || h1.scrollWidth > heading.clientWidth)) {
      size -= 2;
      h1.style.fontSize = `${size}px`;
    }
  }

  document.body.dataset.ready = 'true';
};

fill();
