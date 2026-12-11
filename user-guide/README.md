# RentAll User Guide

The User Guide, in two places:

- **In the app** (click the RentAll logo): signed-in users only, filtered by role.
- **Docs site:** https://api.rentallexchange.com/docs/guide/ (with a PDF), next to the API reference at https://api.rentallexchange.com/docs/api/ (which is open to everyone). The guide is behind the RentAll login (any active RentAll user, at `/docs/login`); the API serves it (`Services/DocsSite.cs`). Pages listed under `exclude_docs` in `mkdocs.yml` (logs and super-admin pages) are left out. Push to `main` to publish; `.github/workflows/deploy-rentall-api.yml` builds both sites into the API image. The old address, docs.rentallexchange.com, redirects there.

- `pages/` holds one Markdown page per menu topic. The file path is the topic id from `RentAll.Ui/.../user-guide/user-guide-toc-registry.ts`, e.g. `accounting/bank/deposits.md`. A new menu topic needs a page with the same path.
- `mkdocs.yml` sets the public site's menu. The app builds its own menu from each user's access.
- Access: a page can limit who may read it with front matter at the top, using user group names:

      ---
      roles: [Admin, OfficeAdmin]
      ---

  The API checks the page and each parent page (`accounting.md`, `accounting/bank.md` ...). SuperAdmin reads everything. A page with no `roles` is open to every signed-in user.
- Pictures: put them in an `images` folder next to the page and link them relatively, e.g. `![Deposits list](images/deposits-list.png)`. The API embeds them when it serves the page. Pages mark where a picture is still needed with an HTML comment, `<!-- Screenshot: ... -->`, which is not shown in the app or on the public site. Use demonstration data in screenshots; never show customer, banking or access-code information.
- Pages were written from the code. When behavior changes, update the page in the same change.
- Links between pages are relative Markdown links (`[Deposits](../bank/deposits.md)`); they work in the app and on the public site.

Preview locally:

    pip install -r requirements.txt
    mkdocs serve

Deploy: the pages are copied into the API build (`RentAll.Api.csproj`, `UserGuide` folder), so a change ships with the next API deploy.
