# DevToAnnouncer

Publishes a CreditAI release article to [dev.to](https://dev.to) via API key.

```bash
export DRY_RUN=true
export RELEASE_TAG=v0.0.1-beta
export RELEASE_BODY="- feat: ..."
export REPO_URL=https://github.com/vitorcastro78/CreditAI
export DEVTO_API_KEY=...
dotnet run --project tools/devto-announcer -- post
```
