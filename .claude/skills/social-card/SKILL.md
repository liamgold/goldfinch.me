---
name: social-card
description: Create or edit the 1200 x 630 social images (Open Graph images) shown when a goldfinch.me page is shared. Use when a new post is about to be published, when someone asks for a social image, share image, OG image or link preview, or when the default card needs to change.
---

# Social cards

The site matches images to pages by URL path, with no CMS field. `/blog/my-post` uses `src/Goldfinch.Web/wwwroot/images/social/blog/my-post.png`. A page without an image uses the default card, `wwwroot/images/social-card.png`. The home page always uses the default card.

## Choose a template

Read the post and look at its images, then recommend one option and say why. Agree it with the user before you render.

| Template | Use it when |
|---|---|
| `image` | The post has a strong image, at least 1200px wide, that still makes sense when cropped to 1200 x 630. Add `-NoBadge` to leave out the `liam@goldfinch` badge. |
| `title-image` | The post has a useful screenshot or diagram that is too small or the wrong shape to fill the card. |
| `title` | There is no useful image. Every blog post has at least this card. |

Pages that are not blog posts use the default card.

Prefer a template with a real image. Google advises against generic logos and text-heavy images, and link previews usually show the title anyway. A finished feature, a diagram or a before and after works better than a settings dialog.

## Render

Get the page's URL path from the user, or from the local site if the page is there. Use the URL slug, not the title.

Build the E2E project once, because the script uses its copy of Playwright. Then run, from the repo root:

```powershell
.claude/skills/social-card/render.ps1 -Template title-image -Page blog/post-slug -Title 'Post title' -Image C:\path\feature.png
```

The script saves the image where the site looks for it. To compare options first, add `-Output` with a path outside the repo.

Look at the result before you show it to the user. Check that the title isn't cramped, the image is sharp and nothing important is cropped. Shorten a long title if it helps. Crop a screenshot to its main part first, so it is clear in a small preview, but keep the crop at least 560px wide. A smaller one is enlarged and looks blurry.

## Publish

- Commit the image. It must be deployed before the post is shared, so merge it before the post is published.
- Restart the local site to see a new image, because the site lists the images when it starts.
- If a post's title changes, render its card again.
- If a page's URL changes, rename its image. The `EveryImage_BelongsToAPage` test lists images that have no page.
- If the link was shared before, refresh its preview, for example with LinkedIn's Post Inspector.

## Edit the design

- `templates/card.css` has the shared styles, and each template has its own layout. Keep the colours in step with `global.css`.
- To preview a template, open it in a browser with its values in the URL, such as `title.html?title=My%20post`.
- After you change `card.css` or `default.html`, render the default card again and commit it:

  ```powershell
  .claude/skills/social-card/render.ps1 -Template default
  ```
