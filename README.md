# Mealify

Responsive restaurant landing page built with HTML, CSS and JavaScript.

## Run locally

1. Extract the ZIP file.
2. Open the `assignment-5-mealify` folder in VS Code.
3. Open `index.html` in your browser, or use the **Live Server** extension in VS Code and choose **Open with Live Server**.

## Features

- Animated hero/header entrance and floating food image.
- Light/dark theme switch with saved preference (`localStorage`).
- Branded loading screen with a slow-network fallback.
- Responsive layout and smooth in-page navigation.
- Video button opens a relevant YouTube food-preparation video search in a new tab.
- Contact/newsletter demo forms validate and show feedback. They are front-end only and need a backend or form service to actually send messages.

## Publish with GitHub Pages

1. Sign in to GitHub and create a **new public repository** (for example, `mealify-website`).
2. Extract this ZIP, open the project folder in VS Code, then open **Terminal → New Terminal**.
3. Run these commands from inside the `assignment-5-mealify` folder:

   ```bash
   git init
   git add .
   git commit -m "Fix and enhance Mealify website"
   git branch -M main
   git remote add origin https://github.com/YOUR-USERNAME/mealify-website.git
   git push -u origin main
   ```

   Replace `YOUR-USERNAME` with your GitHub username and use your repository's actual URL.
4. On GitHub, open the repository → **Settings → Pages**.
5. Under **Build and deployment**, choose **Deploy from a branch**, select `main` and `/ (root)`, then click **Save**.
6. Wait for the Pages deployment to finish. Your site will be available at:
   `https://YOUR-USERNAME.github.io/mealify-website/`

Keep `index.html`, `Css`, `image`, `webfonts`, and `js` together in the repository so all relative paths continue to work.

## Rate limiting

The two endpoints that write (`POST /api/contact`, `POST /api/newsletter`) share one fixed window of ten
requests in ten minutes per address. The eleventh answers 429 with a `Retry-After` header and a problem
document, and the refused request stores nothing.
`The_eleventh_write_in_ten_minutes_is_refused_and_stores_nothing` proves it by counting the table after
the refusal, not by reading the status code alone.

The README previously said the limiter "does not trip". That was wrong about this project: the limiter
worked, but no refusal carried `Retry-After`, and the probe that produced the claim had been aimed at
the Weather project's forecast endpoint, which had no limit attached. Both halves are fixed, and the
missing header is now set in `OnRejected` where it can be read and tested.

### The bucket was shared by everyone

The first version keyed the limiter on the connection's address, which behind Cloudflare is the edge
rather than the visitor, so all visitors shared one budget of ten writes. The key is now
`CF-Connecting-IP`, with the first `X-Forwarded-For` hop as the fallback, and
`One_caller_exhausting_the_limit_does_not_refuse_another` proves one caller's exhausted budget does
not refuse another.
