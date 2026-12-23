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

## Known gap: rate limiting does not trip

The API configures a rate limiter (a fixed window per address) and attaches it to the endpoint with
`RequireRateLimiting`, and the pipeline calls `UseRateLimiter`. It does not actually refuse requests:
32 rapid requests to the deployed API all answered 200 or 404 and none returned 429, and the same
check in-process could not produce a 429 either. The policy is therefore configured but unproven, and
by the evidence ineffective. This is written down rather than hidden behind a test that was deleted
because it could not pass. The fix is to find why the partition is not shared between requests; until
then, treat the limit as absent.
