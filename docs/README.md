# RentAll API docs

Source for https://api.rentallexchange.com/docs/api/ (MkDocs, Material theme), served by the API and open to everyone (the User Guide beside it is behind the RentAll login); docs.rentallexchange.com redirects there.

- `pages/` — the pages (Markdown). `mkdocs.yml` sets the menu (`nav`).
- New or changed items: wrap text in `<span class="new">…</span>`, or put `<span class="new"></span>` in a table row to highlight the row. Add a line to `pages/changelog.md`.

Preview locally:

    pip install -r requirements.txt
    mkdocs serve

PDF: each deploy also builds `pdf/RentAll-API.pdf` (the whole reference, with a table of contents) and the menu links to it. To build it locally, set `ENABLE_PDF_EXPORT=1` before `mkdocs build` (needs WeasyPrint's Pango libraries).

Deploy: push to `main`. `.github/workflows/deploy-docs.yml` builds and publishes when anything under `docs/` changes.

`external-api.md` is the older single-file reference; it is not part of the site.
