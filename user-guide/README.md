# RentAll User Guide

The User Guide is at https://api.rentallexchange.com/docs/guide/ (the RentAll logo in the app opens it), next to the API reference at https://api.rentallexchange.com/docs/api/, which is open to everyone. The guide is behind the RentAll login (`/docs/login`, any active RentAll user); the API serves it (`RentAll.Api/Services/DocsSite.cs`). Push to `main` to publish: `.github/workflows/deploy-rentall-api-prod.yml` builds both sites (and their PDFs) into the API image. The old address, docs.rentallexchange.com, redirects there.

- `pages/` holds one Markdown page per topic; `mkdocs.yml` sets the menu. Pages listed under `exclude_docs` (logs and super-admin pages) are left out of the site. `pricing.md`, `client-requests.md` and `workflows/onboard-organization.md` are the exceptions: they are on the site for SuperAdmin only (`roles: [SuperAdmin]`) and the `to-pdf` plugin's `exclude_pages` keeps them out of the PDF, which Admins can download.
- Access: like the app's menus, a page can limit who sees it with front matter at the top:

      ---
      roles: [Admin, OfficeAdmin]          # the user needs one of these user groups
      features: [Accounting]               # the organization needs all of these features
      featureExemptRoles: [Admin, ITAdmin] # these user groups skip the feature check
      hideForPartner: true                 # hidden for Partner admins and Partner organizations
      ---

  A page also follows the rules of the pages above it (`accounting.md` applies to `accounting/...`). SuperAdmin sees everything; a page with no rules is open to every signed-in user. `build_access.py` turns these into `guide-access.json` at deploy time; the API blocks hidden pages, leaves them out of search, and the menu removes them (`pages/javascripts/nav.js`). The full-guide PDF holds every page, so only Admin and SuperAdmin can download it.
- Pictures: put them in an `images` folder next to the page and link them relatively, e.g. `![Deposits list](images/deposits-list.png)`. Pages mark where a picture is still needed with an HTML comment, `<!-- Screenshot: ... -->`, which is not shown. Use demonstration data in screenshots; never show customer, banking or access-code information.
- Pages were written from the code. When behavior changes, update the page in the same change.
- Links between pages are relative Markdown links (`[Deposits](../bank/deposits.md)`).

Preview locally (from RentAll.Api): `.\preview-docs.ps1`, or `mkdocs serve -f user-guide/mkdocs.serve.yml -a 127.0.0.1:8001`. Local previews show every page; the access rules apply on the deployed site.
