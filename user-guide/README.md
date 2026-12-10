# RentAll User Guide

The in-app User Guide (click the RentAll logo). Signed-in users only; it is not published as a public site.

- `pages/` holds one Markdown page per menu topic. The file path is the topic id from `RentAll.Ui/.../user-guide/user-guide-toc-registry.ts`, e.g. `accounting/bank/deposits.md`. A new menu topic needs a page with the same path.
- `mkdocs.yml` sets the menu for local preview only. The app builds its own menu from each user's access.
- Access: a page can limit who may read it with front matter at the top, using user group names:

      ---
      roles: [Admin, OfficeAdmin]
      ---

  The API checks the page and each parent page (`accounting.md`, `accounting/bank.md` ...). SuperAdmin reads everything. A page with no `roles` is open to every signed-in user.
- Pictures: put them in an `images` folder next to the page and link them relatively, e.g. `![Deposits list](images/deposits-list.png)`. The API embeds them when it serves the page. Pages mark where a picture is still needed with `> **Screenshot to add:** ...`.
- Each page ends with `## Still to write` listing what is missing. Remove items as they are written.

Preview locally:

    pip install -r requirements.txt
    mkdocs serve

Deploy: the pages are copied into the API build (`RentAll.Api.csproj`, `UserGuide` folder), so a change ships with the next API deploy.
