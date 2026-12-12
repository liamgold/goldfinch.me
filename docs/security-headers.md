# Security headers

The site sends its security headers from two places:

- **`SecurityHeadersMiddleware`** (`src/Goldfinch.Web/Middleware`) sets `Strict-Transport-Security`,
  `X-Frame-Options`, `X-Content-Type-Options`, `Referrer-Policy` and `Permissions-Policy` on every
  response, including static files and error pages.
- **The CSP management module** (`XperienceCommunity.CSP`) builds the `Content-Security-Policy`
  header from configurations in the admin, under **Configuration > CSP management**.

Cloudflare only adds its own `NEL` and `Report-To` headers.

## CSP configurations

The CSP configurations are stored in the database, not in the CI repository, so each environment
needs them set up in the admin. Each configuration is one source, plus the directives it applies to.

| Source Url | Directives |
|---|---|
| `'self'` | `default-src`, `frame-src`, `base-uri`, `form-action`, `frame-ancestors` |
| `https://www.youtube-nocookie.com` | `frame-src` |
| `'none'` | `object-src` |

The module combines them into one header:

```
default-src 'self'; frame-src 'self' https://www.youtube-nocookie.com; base-uri 'self'; form-action 'self'; frame-ancestors 'self'; object-src 'none'; report-to xbyk-csp-report
```

The module only adds the header to HTML pages, and skips preview and Page Builder.

`SecurityHeadersTests` in the e2e tests checks for these directives, so it fails on a database
that doesn't have the configurations.

## Checking a change

- After deploying, scan the site on [securityheaders.com](https://securityheaders.com/).
- Blocked requests appear under **CSP management > Violation reports** in the admin.
