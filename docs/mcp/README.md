# Connect an AI assistant to a web site with MCP

FuseCP can expose each hosted web site to an AI assistant through the
**Model Context Protocol (MCP)**. Once connected, the assistant can work on that one
site for you: upload and download files, query and manage its databases, create FTP
accounts, fix SSL certificates, switch the ASP.NET / .NET Core / PHP version and
restart the site, all from a chat.

This guide covers turning access on, connecting the common AI clients, what each
permission allows, and how to fix common problems.

---

## 1. How it works

```
 AI client (Claude, ChatGPT, Gemini, Cursor, VS Code …)
        │  HTTPS  POST /mcp   Authorization: Bearer fcpmcp_…
        ▼
 FuseCP portal / Enterprise Server ──► web server (IIS) · SQL Server / MySQL · FTP · Let's Encrypt
```

* Every web site gets its **own access token**. A token only works for the site it was
  created for.
* A token carries **permissions** (scopes) that you choose: read files, change files,
  query databases, manage databases, FTP, SSL, site configuration.
* Calls run as the **owner of the hosting space**, so the hosting plan's quotas, the
  normal permission checks and the **audit log** all still apply.
* File access is limited to the **site folder** (for example `\example.com\`, which holds
  `wwwroot`). Databases and FTP accounts belong to the whole hosting space, so the AI
  can see and manage the space's databases and FTP accounts.
* FuseCP stores only a SHA-256 hash of the token. The plain token is **shown once**, when
  you generate it.

---

## 2. Turn on AI access for a site

1. Sign in to the control panel and open **Web Sites → _your site_**.
2. Open the **AI / MCP** tab (after *Management* / *SSL*).
3. Tick the permissions the AI should have (see [section 5](#5-permissions-and-tools)).
4. Click **Generate access token**.
5. **Copy the token now.** It is shown only once. The copy-ready setup snippets on the
   tab are filled in with the real token while it is on screen.

![The AI / MCP tab in Web Site Properties](images/01-ai-mcp-tab.png)

<img src="images/08-permissions.png" alt="Permissions and token buttons" width="420">

On the same tab you can:

| Button | What it does |
|---|---|
| **Save permissions** | Changes what the existing token may do. The token stays the same. |
| **Regenerate token** | Issues a new token. The old one stops working immediately. |
| **Revoke access** | Turns AI access off. Connected clients lose access immediately. |

The tab also shows when the token was created and when it was last used.

---

## 3. Endpoint and token

| | Value |
|---|---|
| MCP server URL | `https://<your-panel>/mcp` (shown on the tab) |
| Transport | Streamable HTTP (JSON responses), MCP protocol versions 2024-11-05 to 2025-11-25 |
| Token format | `fcpmcp_<siteId>_<43 random characters>` |

The token can be sent in any one of three ways:

1. **Header (recommended):** `Authorization: Bearer fcpmcp_…`
2. Header `X-FuseCP-Mcp-Token: fcpmcp_…`
3. **In the URL:** `https://<your-panel>/mcp/fcpmcp_…`. Use this only for web apps
   that cannot send headers (claude.ai, ChatGPT connectors). With this form **the URL itself is the
   secret**, so do not paste it anywhere public.

> Always use **HTTPS** in production. Over plain HTTP the token can be read on the wire.

---

## 4. Connect your AI client

In the examples below, replace `https://panel.example.com/mcp` and the token with the
values from the AI / MCP tab, and `fusecp-example-com` with any name you like.

### Claude Code (CLI)

<img src="images/02-client-claude-code.png" alt="Claude Code snippet" width="420">

```bash
claude mcp add --transport http fusecp-example-com https://panel.example.com/mcp \
  --header "Authorization: Bearer fcpmcp_12_xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"
```

Check it with `claude mcp list`, then ask for example *"Show me the site info"*.
Add `--scope project` to share the server config with a repository. If you do, keep the
token in an environment variable and do not commit it.

### Claude Desktop

<img src="images/03-client-claude-desktop.png" alt="Claude Desktop / Cursor snippet" width="420">

Claude Desktop starts local (stdio) servers, so use the small `mcp-remote` bridge
(needs [Node.js](https://nodejs.org) 18+). Open **Settings → Developer → Edit Config**
and add:

```json
{
  "mcpServers": {
    "fusecp-example-com": {
      "command": "npx",
      "args": [
        "-y", "mcp-remote", "https://panel.example.com/mcp",
        "--header", "Authorization: Bearer fcpmcp_12_xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"
      ]
    }
  }
}
```

Restart Claude Desktop. The FuseCP tools then appear under the tools (🔨) icon.

### Cursor

Edit `~/.cursor/mcp.json` (all projects) or `.cursor/mcp.json` (one project):

```json
{
  "mcpServers": {
    "fusecp-example-com": {
      "url": "https://panel.example.com/mcp",
      "headers": { "Authorization": "Bearer fcpmcp_12_xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx" }
    }
  }
}
```

(The `npx mcp-remote` form from Claude Desktop also works.)

### VS Code (GitHub Copilot agent mode)

<img src="images/04-client-vscode.png" alt="VS Code snippet" width="420">

Create `.vscode/mcp.json`:

```json
{
  "servers": {
    "fusecp-example-com": {
      "type": "http",
      "url": "https://panel.example.com/mcp",
      "headers": { "Authorization": "Bearer fcpmcp_12_xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx" }
    }
  }
}
```

To avoid storing the token in the file, VS Code can prompt for it:

```json
{
  "inputs": [{ "type": "promptString", "id": "fusecp-token", "description": "FuseCP MCP token", "password": true }],
  "servers": {
    "fusecp-example-com": {
      "type": "http",
      "url": "https://panel.example.com/mcp",
      "headers": { "Authorization": "Bearer ${input:fusecp-token}" }
    }
  }
}
```

### Windsurf, Cline, Zed and other clients

Any client that supports remote **Streamable HTTP** MCP servers with custom headers works
with the URL plus the `Authorization` header. Clients that only support local (stdio)
servers can use `npx -y mcp-remote <url> --header "Authorization: Bearer <token>"`.

### claude.ai (web / mobile)

<img src="images/05-client-claude-ai.png" alt="claude.ai connector URL" width="420">

claude.ai adds remote servers as **custom connectors** and cannot send custom headers,
so use the URL form with the token in the path (the **claude.ai** tab shows it ready to copy):

```
https://panel.example.com/mcp/fcpmcp_12_xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx
```

*Settings → Connectors → Add custom connector*, paste the URL, leave OAuth empty.

### ChatGPT

<img src="images/06-client-chatgpt.png" alt="ChatGPT connector steps" width="420">

ChatGPT connects custom MCP servers in **Developer mode** (Plus, Pro, Business, Enterprise
and Edu plans). It cannot send custom headers either, so it also uses the URL form
(the **ChatGPT** tab shows it ready to copy).

1. *Settings → Apps & Connectors → Advanced settings* → turn on **Developer mode**.
2. Back in *Apps & Connectors* click **Create**. Enter a name (e.g. `demo.local hosting`),
   paste the URL as *MCP Server URL*, set *Authentication* to **No authentication**
   (the token is inside the URL), tick that you trust the connector and click *Create*.
3. In a chat click **+** → *Developer mode* and select the connector. ChatGPT asks you to
   confirm every action that changes something.

Developers using the OpenAI Responses API can pass the header instead of the URL token:

```json
"tools": [{
  "type": "mcp",
  "server_label": "fusecp_site",
  "server_url": "https://panel.example.com/mcp",
  "headers": { "Authorization": "Bearer fcpmcp_12_xxxxxxxx" },
  "require_approval": "always"
}]
```

### Gemini (Gemini CLI)

<img src="images/07-client-gemini.png" alt="Gemini CLI command and settings.json" width="420">

Gemini CLI supports remote Streamable HTTP servers with headers. Run:

```bash
gemini mcp add --transport http fusecp-demo-local https://panel.example.com/mcp \
  --header "Authorization: Bearer fcpmcp_12_xxxxxxxx"
```

or add it to `~/.gemini/settings.json` (or `.gemini/settings.json` in a project):

```json
{
  "mcpServers": {
    "fusecp-demo-local": {
      "httpUrl": "https://panel.example.com/mcp",
      "headers": { "Authorization": "Bearer fcpmcp_12_xxxxxxxx" }
    }
  }
}
```

Start `gemini` and type `/mcp` to see the server and its tools. Note the key is `httpUrl`
(Streamable HTTP), not `url` (that one means the older SSE transport). Gemini Code Assist
agent mode in VS Code / JetBrains reads the same `settings.json`.

> **Public HTTPS needed for cloud apps.** claude.ai and ChatGPT connect from their own
> servers on the internet, so the panel must be reachable over **HTTPS** with a public
> name. A LAN address such as `http://192.168.x.x/mcp` only works with clients running on
> your own computer (Claude Code, Claude Desktop, Cursor, VS Code, Gemini CLI). The tab shows
> a warning when the address is not public HTTPS.

### Test with curl

```bash
curl -s https://panel.example.com/mcp \
  -H "Authorization: Bearer fcpmcp_12_xxxx…" \
  -H "Content-Type: application/json" \
  -d '{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"site_info","arguments":{}}}'
```

---

## 5. Permissions and tools

The AI only sees the tools that the token's permissions allow. `site_info` is always
available.

| Permission (scope) | Tools | Allows |
|---|---|---|
| — | `site_info` | Domains, bindings, folders, state, ASP.NET/PHP version, SSL, available DB engines |
| **Read files** `files.read` | `files_list`, `files_read` | Browse and download files in the site folder |
| **Change files** `files.write` | `files_write`, `files_create_folder`, `files_delete`, `files_move`, `files_copy`, `files_zip`, `files_unzip` | Upload, edit, rename, delete, zip and unzip |
| **Query databases** `db.read` | `db_list`, `db_query` | List databases and users; run queries **with a database user's own login** |
| **Manage databases** `db.write` | `db_create`, `db_user_create`, `db_user_update`, `db_execute`, `db_backup`, `db_restore`, `db_delete` | Create and delete databases and users, change passwords and grants, run SQL that changes data or schema, back up and restore |
| **FTP accounts** `ftp` | `ftp_list`, `ftp_create`, `ftp_update`, `ftp_delete` | Manage FTP accounts whose home folder is inside this site |
| **SSL certificates** `ssl` | `ssl_status`, `ssl_install_letsencrypt`, `ssl_install_pfx`, `ssl_delete` | Check expiry, issue or renew Let's Encrypt, install a PFX, remove |
| **Site configuration** `site` | `site_set_aspnet`, `site_configure_dotnet_core`, `site_set_php`, `site_update_settings`, `site_control` | .NET Framework version, ASP.NET Core hosting, PHP version, default documents and IIS options, start/stop/restart, recycle the app pool |

### Tool reference

| Tool | Main arguments |
|---|---|
| `site_info` | — |
| `site_control` | `action`: `start` · `stop` · `restart` · `start_pool` · `stop_pool` · `recycle_pool` |
| `site_set_aspnet` | `version`: `4I` (4.x integrated) · `4` · `2I` · `2` · `""`; only versions allowed by the plan |
| `site_configure_dotnet_core` | `main_dll` *or* `process_path`, `hosting_model` (`inprocess`/`outofprocess`), `environment`, `env_vars`, `arguments`, `stdout_log` |
| `site_set_php` | `version` from `site_info.php.available` |
| `site_update_settings` | `default_documents[]`, `directory_browsing`, `parent_paths`, `write_permissions`, `dynamic_compression`, `static_compression`, `redirect_url` |
| `files_list` | `path` (default `/`), `mask` |
| `files_read` | `path`, `offset`, `length`, `encoding` (`auto`/`text`/`base64`); max 4 MB per call |
| `files_write` | `path`, `content` *or* `content_base64`, `append`; max 16 MB per call, folders created automatically |
| `files_create_folder` | `path` |
| `files_delete` | `paths[]` |
| `files_move` | `paths[]`, `destination` *or* `new_name` (rename) |
| `files_copy` | `paths[]`, `destination` |
| `files_zip` / `files_unzip` | `paths[]`, `archive` |
| `db_list` | — |
| `db_query` / `db_execute` | `database`, `username`, `password`, `sql`; up to 500 rows per result set |
| `db_create` | `engine` (e.g. `MsSQL2022`, `MySQL8`, `MariaDB`), `name`, `users[]` |
| `db_user_create` | `engine`, `username`, `password`, `databases[]` |
| `db_user_update` | `user`, `password`, `databases[]` |
| `db_backup` | `database`, `folder` (default `backups`), `zip` |
| `db_restore` | `database`, `file` (a `.bak`/`.sql`/`.zip` in the site folder) |
| `db_delete` | `database` and/or `user` |
| `ftp_create` | `username`, `password`, `folder` (in the site), `can_read`, `can_write` |
| `ftp_update` | `account`, `password`, `folder`, `can_read`, `can_write`, `enabled` |
| `ftp_delete` | `account` |
| `ssl_install_letsencrypt` | `email` (optional) |
| `ssl_install_pfx` | `pfx_base64` *or* `pfx_file`, `password` |

**Paths** are relative to the site folder: `/` is the site folder, and `wwwroot/` (see
`site_info.web_root`) is the public web root. `..` is rejected.

**Database credentials:** FuseCP never stores database passwords in readable form, and
queries never run with the server's admin login. The AI must use a database user's own
username and password, so the database server enforces that user's rights. If the AI has
**Manage databases**, it can create a user or reset a password itself.

---

## 6. Things you can ask

* *"Show me what's on this site and which .NET version it runs."*
* *"Download `wwwroot/web.config` and explain why the site returns 500."*
* *"Here is my published ASP.NET Core 8 app (zip). Upload it to wwwroot, unzip it,
  configure the site for .NET Core with `MyShop.dll`, and recycle the app pool."*
* *"Create a MySQL 8 database `shop` and a user `shop_app`, then put the connection
  string into `wwwroot/appsettings.Production.json`."*
* *"Back up the `shop` database, then add an index on `Orders(CustomerId)`."*
* *"The SSL certificate expired. Check it and install a new Let's Encrypt certificate."*
* *"Create an FTP account `designer` that can only write to `wwwroot/images`."*
* *"Switch PHP to 8.3 and turn on dynamic compression."*

### Typical workflow: deploy an ASP.NET Core app

1. `dotnet publish -c Release -o out` on your machine, then zip `out`.
2. AI: `files_write` the zip to `wwwroot/deploy.zip`, sending it in chunks with
   `append=true` if it is larger than 16 MB.
3. AI: `files_unzip` → `files_delete` the zip.
4. AI: `site_configure_dotnet_core` with `main_dll: "MyApp.dll"`. This writes
   `web.config` for the ASP.NET Core Module, keeps a backup of the old one and recycles
   the pool.
5. If you get HTTP 500.30 or 500.31: run it again with `stdout_log: true`, reload the site,
   and have the AI read `wwwroot/logs/stdout_*.log`.

> The matching **.NET Hosting Bundle** (for example .NET 8 or .NET 10) must be installed on the
> web server by the hosting administrator. The AI cannot install server software.

---

## 7. Security checklist

* Grant only the permissions you need. **Read files** plus **Query databases** is a
  safe read-only setup.
* Treat the token like a password. If it leaks, click **Regenerate token**.
* Prefer the header form. Use the URL form only for web apps, and never share that URL.
* Revoke access when you are done with a project.
* Every change runs through the normal FuseCP controllers and is written to the
  **Audit Log** under the hosting space owner (task names such as `WEB_SITE / UPDATE`,
  `SQL_DATABASE / ADD`, `WEB_SITE / MCP_ENABLE`).
* The AI cannot leave the site folder for files, cannot exceed plan quotas, cannot
  access other customers' spaces, and cannot run SQL as the server administrator.
* Destructive tools (`files_delete`, `db_delete`, `db_restore`, `db_execute`,
  `ftp_delete`, `ssl_delete`) are marked as such to the AI client, so most clients ask you
  before running them.

---

## 8. Notes for hosting administrators

* The endpoint is built into the Enterprise Server (.NET 10). When the Enterprise Server
  is embedded in the portal (`assembly://FuseCP.EnterpriseServer`), it is served at
  `https://<portal>/mcp`. With a separate Enterprise Server it is served at
  `<EnterpriseServer URL>/mcp`.
* If the portal runs behind a reverse proxy, or the Enterprise Server is not reachable
  from the internet, set the public URL in `App_Data/SiteSettings.config`. Requests to
  that URL must reach an Enterprise Server's `/mcp`:

  ```xml
  <McpEndpointUrl>https://panel.example.com/mcp</McpEndpointUrl>
  ```

* Requests are limited to 24 MB. If IIS sits in front, make sure
  `maxAllowedContentLength` allows at least that.
* Token data is stored in the `SystemSettings` table (`SettingsName = 'McpAccess.<siteId>'`)
  as a hash. Deleting those rows revokes access.
* Let's Encrypt and PHP versions depend on the web server service settings (SSL e-mail,
  installed PHP versions), the same as in the control panel.
* This guide is also served by the portal at `/Docs/mcp.html` (linked from the tab), with
  light, dark and phone layouts:

  <img src="images/09-guide.png" alt="Guide, light" width="32%"> <img src="images/10-guide-dark.png" alt="Guide, dark" width="32%"> <img src="images/11-guide-phone.png" alt="Guide, phone" width="14%">

---

## 9. Troubleshooting

| Symptom | Fix |
|---|---|
| `401 Invalid or revoked access token` | Token mistyped, regenerated or revoked. Copy a fresh token from the AI / MCP tab. |
| The AI says a tool "does not have the … scope" | Tick that permission and click **Save permissions**. Reconnect or refresh tools in the client. |
| Tools don't appear in the client | Check the URL ends in `/mcp`, the client supports Streamable HTTP (or use `mcp-remote`), and HTTPS is valid. |
| `db_query`: *Login failed* | Wrong DB user or password, or the user has no access to that database. Use `db_user_update` to reset it. |
| `db_create`: FuseCP error -… | Plan quota for databases reached, or the engine is not in the plan. Check `site_info.database_engines`. |
| Let's Encrypt fails | The domains must resolve to this server's IP and port 80 must be reachable. Check DNS first. |
| ASP.NET Core site shows 500.19 | The ASP.NET Core Module or Hosting Bundle is missing on the server. Contact the host. |
| ASP.NET Core site shows 500.30 / 500.31 | The app failed to start or the runtime version is missing. Enable `stdout_log` and read `wwwroot/logs`. |
| Large upload fails | Send the file in pieces of 16 MB or less: first call normal, later calls with `append: true`. |
