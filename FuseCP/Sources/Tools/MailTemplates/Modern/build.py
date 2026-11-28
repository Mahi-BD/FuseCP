#!/usr/bin/env python3
"""
Builds the modern FuseCP mail templates.

    python3 build.py          -> writes <SettingsName>.html / .txt next to this file
                                 and apply-modern-mail-templates.sql

Template syntax reminders (FuseCP / SolidCP template engine):
  * #expr#  is evaluated, so every literal "#" (CSS colours!) must be written "##".
  * Never use numeric HTML entities (&#160;) for the same reason - use named ones.
  * HostedSoluitonReportSummaryLetter is sent WITHOUT evaluation, so its "##"
    are turned back into "#" below.

Layout: email-client safe (tables + inline styles, 600px card, one tiny <style>
block only for the phone breakpoint, which clients that strip it simply ignore).
"""
import os, re

HERE = os.path.dirname(os.path.abspath(__file__))

# ---------------------------------------------------------------- brand --
BRAND   = 'Hosting Company'
PANEL   = 'https://panel.hostingcompany.com'
SUPPORT = 'support@hostingcompany.com'
SITE    = 'https://hostingcompany.com'

# ---------------------------------------------------------------- tokens --
ACCENT  = '##0b6fc2'
ACCENT_SOFT = '##e8f1fb'
INK     = '##0f172a'
TEXT    = '##334155'
MUTED   = '##64748b'
LINE    = '##e2e8f0'
SOFT    = '##f8fafc'
PAGE    = '##eef2f7'
WARN_BG = '##fff7e6'
WARN_BD = '##f5c26b'
WARN_TX = '##7a4b00'
OK_BG   = '##ecfdf3'
OK_TX   = '##067647'
FONT = "-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Helvetica,Arial,sans-serif"
MONO = "SFMono-Regular,Consolas,'Liberation Mono',Menlo,monospace"


# ------------------------------------------------------------ components --
def wordmark():
    initial = BRAND[0].upper()
    return (f'<table role="presentation" cellpadding="0" cellspacing="0" border="0"><tr>'
            f'<td width="34" height="34" align="center" valign="middle" style="width:34px;height:34px;background:{ACCENT};'
            f'border-radius:9px;font-family:{FONT};font-size:17px;font-weight:700;line-height:34px;color:##ffffff;">{initial}</td>'
            f'<td style="padding-left:10px;font-family:{FONT};font-size:17px;font-weight:700;color:{INK};">{BRAND}</td>'
            f'</tr></table>')


def brand(logo):
    if not logo:
        return wordmark()
    return (f'<ad:if test="#isnotempty(logoUrl)#"><img src="#logoUrl#" alt="{BRAND}" height="36" '
            f'style="display:block;height:36px;width:auto;border:0;outline:none;" />'
            f'<ad:else>{wordmark()}</ad:if>')


def page(title, preheader, eyebrow, heading, body, logo=False, footer_note=None):
    note = footer_note or 'This message was sent automatically by the hosting control panel.'
    return f'''<!DOCTYPE html>
<html lang="en" xmlns="http://www.w3.org/1999/xhtml">
<head>
<meta charset="utf-8" />
<meta name="viewport" content="width=device-width, initial-scale=1" />
<meta name="x-apple-disable-message-reformatting" />
<title>{title}</title>
<style type="text/css">
  body {{ margin:0; padding:0; }}
  a {{ color:{ACCENT}; }}
  @media only screen and (max-width:620px) {{
    .fcp-wrap {{ width:100% !important; }}
    .fcp-pad {{ padding-left:22px !important; padding-right:22px !important; }}
    .fcp-kv td {{ display:block !important; width:auto !important; }}
    .fcp-kv td.fcp-k {{ border-bottom:0 !important; padding-bottom:2px !important; }}
    .fcp-kv td.fcp-v {{ border-top:0 !important; padding-top:2px !important; background:{SOFT} !important; }}
    .fcp-hide-sm {{ display:none !important; }}
    .fcp-grid th, .fcp-grid td {{ padding:8px 8px !important; font-size:12px !important; }}
    .fcp-grid th {{ letter-spacing:0 !important; font-size:10px !important; }}
    .fcp-grid td span {{ font-size:12px !important; word-break:break-all; }}
    .fcp-grid td {{ word-break:break-word; }}
  }}
</style>
</head>
<body style="margin:0;padding:0;background:{PAGE};">
<div style="display:none;max-height:0;overflow:hidden;opacity:0;color:{PAGE};">{preheader}</div>
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background:{PAGE};">
<tr><td align="center" style="padding:32px 12px 40px 12px;">
<table role="presentation" class="fcp-wrap" width="600" cellpadding="0" cellspacing="0" border="0" style="width:600px;max-width:600px;">
<tr><td style="padding:0 6px 18px 6px;">{brand(logo)}</td></tr>
<tr><td style="background:##ffffff;border:1px solid {LINE};border-radius:14px;">
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0">
<tr><td style="height:4px;line-height:4px;font-size:0;background:{ACCENT};border-radius:14px 14px 0 0;">&nbsp;</td></tr>
<tr><td class="fcp-pad" style="padding:32px 40px 4px 40px;font-family:{FONT};">
<div style="font-size:12px;line-height:16px;font-weight:700;letter-spacing:1px;text-transform:uppercase;color:{ACCENT};">{eyebrow}</div>
<h1 style="margin:8px 0 0 0;font-size:24px;line-height:32px;font-weight:700;color:{INK};">{heading}</h1>
</td></tr>
<tr><td class="fcp-pad" style="padding:4px 40px 36px 40px;font-family:{FONT};font-size:15px;line-height:24px;color:{TEXT};">
{body}
</td></tr>
</table>
</td></tr>
<tr><td style="padding:22px 16px 0 16px;text-align:center;font-family:{FONT};font-size:12px;line-height:19px;color:{MUTED};">
Need help? Contact us at <a href="mailto:{SUPPORT}" style="color:{ACCENT};text-decoration:none;">{SUPPORT}</a><br />
<a href="{SITE}" style="color:{MUTED};text-decoration:none;">{BRAND}</a> &middot; <a href="{PANEL}" style="color:{MUTED};text-decoration:none;">Control panel</a><br />
<span style="color:##94a3b8;">{note}</span>
</td></tr>
</table>
</td></tr>
</table>
</body>
</html>
'''


def p(html, top=16, size=15, color=TEXT):
    return f'<p style="margin:{top}px 0 0 0;font-size:{size}px;line-height:{int(size*1.6)}px;color:{color};">{html}</p>\n'


def small(html, top=12):
    return p(html, top, 13, MUTED)


def h2(text, top=32):
    return (f'<h2 style="margin:{top}px 0 12px 0;padding:0 0 8px 0;border-bottom:1px solid {LINE};'
            f'font-size:16px;line-height:24px;font-weight:700;color:{INK};">{text}</h2>\n')


def h3(text, badge=None, top=22):
    b = (f' <span style="display:inline-block;margin-left:6px;padding:1px 9px;border-radius:999px;background:{ACCENT_SOFT};'
         f'color:{ACCENT};font-size:12px;font-weight:600;line-height:20px;vertical-align:middle;">{badge}</span>') if badge else ''
    return f'<h3 style="margin:{top}px 0 10px 0;font-size:15px;line-height:22px;font-weight:700;color:{INK};">{text}{b}</h3>\n'


def mono(v):
    return f'<span style="font-family:{MONO};font-size:13px;">{v}</span>'


def link(href, text=None):
    return f'<a href="{href}" target="_blank" style="color:{ACCENT};text-decoration:none;word-break:break-all;">{text or href}</a>'


def kv_row(label, value, first=False):
    """One label/value row. Rows after the first draw a hairline on top."""
    bt = '' if first else f'border-top:1px solid {LINE};'
    return (f'<tr><td class="fcp-k" width="42%" valign="top" style="{bt}padding:11px 16px;background:{SOFT};font-size:13px;line-height:20px;color:{MUTED};">{label}</td>'
            f'<td class="fcp-v" valign="top" style="{bt}padding:11px 16px;font-size:14px;line-height:20px;font-weight:600;color:{INK};word-break:break-word;">{value}</td></tr>\n')


def kv(rows, top=12):
    """rows: list of (label, value) tuples or raw strings (pre-built rows / ad: wrappers)."""
    out, first = [], True
    for r in rows:
        if isinstance(r, tuple):
            out.append(kv_row(r[0], r[1], first)); first = False
        else:
            out.append(r)
    return (f'<table role="presentation" class="fcp-kv" width="100%" cellpadding="0" cellspacing="0" border="0" '
            f'style="margin:{top}px 0 0 0;border:1px solid {LINE};border-radius:10px;border-collapse:separate;overflow:hidden;">\n'
            + ''.join(out) + '</table>\n')


def grid(headers, row_cells, foreach=None, top=12, empty=None):
    """Data table. row_cells: list of cell html (may contain ad:if). foreach: (collection, var)."""
    th = ''.join(f'<th align="left" style="padding:10px 14px;background:{SOFT};border-bottom:1px solid {LINE};font-size:11px;'
                 f'line-height:16px;font-weight:700;letter-spacing:.6px;text-transform:uppercase;color:{MUTED};">{h}</th>'
                 if not h.startswith('<ad:') else h for h in headers)
    td = ''.join(c if c.startswith('<ad:') else
                 f'<td valign="top" style="padding:11px 14px;border-top:1px solid {LINE};font-size:14px;line-height:20px;color:{INK};">{c}</td>'
                 for c in row_cells)
    row = f'<tr>{td}</tr>\n'
    if foreach:
        coll, var = foreach
        row = f'<ad:foreach collection="#{coll}#" var="{var}" index="i">\n{row}</ad:foreach>\n'
    return (f'<table role="presentation" class="fcp-grid" width="100%" cellpadding="0" cellspacing="0" border="0" '
            f'style="margin:{top}px 0 0 0;border:1px solid {LINE};border-radius:10px;border-collapse:separate;overflow:hidden;">\n'
            f'<thead><tr>{th}</tr></thead>\n<tbody>\n{row}</tbody>\n</table>\n')


def lines(collection, var, cell, top=12):
    """Simple single-column list inside a bordered box (name servers, sites...)."""
    return (f'<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" '
            f'style="margin:{top}px 0 0 0;border:1px solid {LINE};border-radius:10px;border-collapse:separate;overflow:hidden;">\n'
            f'<ad:foreach collection="#{collection}#" var="{var}" index="i">\n'
            f'<tr><td style="padding:10px 16px;border-bottom:1px solid {LINE};font-size:14px;line-height:20px;color:{INK};">{cell}</td></tr>\n'
            f'</ad:foreach>\n</table>\n')


def codebox(value, top=12):
    return (f'<div style="margin:{top}px 0 0 0;padding:12px 16px;background:{SOFT};border:1px solid {LINE};border-radius:10px;'
            f'font-family:{MONO};font-size:13px;line-height:20px;color:{INK};word-break:break-all;">{value}</div>\n')


def bigcode(value):
    return (f'<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:24px 0 0 0;">'
            f'<tr><td align="center" style="padding:22px 16px;background:{SOFT};border:1px dashed ##cbd5e1;border-radius:12px;'
            f'font-family:{MONO};font-size:32px;line-height:40px;font-weight:700;letter-spacing:10px;color:{INK};">{value}</td></tr></table>\n')


def button(href, label, top=24):
    return (f'<table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:{top}px 0 0 0;"><tr>'
            f'<td align="center" bgcolor="{ACCENT}" style="border-radius:8px;background:{ACCENT};">'
            f'<a href="{href}" target="_blank" style="display:inline-block;padding:12px 26px;font-family:{FONT};font-size:15px;'
            f'line-height:20px;font-weight:600;color:##ffffff;text-decoration:none;border-radius:8px;">{label}</a>'
            f'</td></tr></table>\n')


def button_fallback(href):
    return small(f'Button not working? Copy this link into your browser:<br />{link(href)}', 14)


def callout(html, tone='info', top=20):
    bg, bd, tx = {'info': (ACCENT_SOFT, ACCENT, '##0b4a85'),
                  'warn': (WARN_BG, WARN_BD, WARN_TX),
                  'ok':   (OK_BG, '##32d583', OK_TX)}[tone]
    return (f'<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:{top}px 0 0 0;">'
            f'<tr><td style="padding:12px 16px;background:{bg};border-left:4px solid {bd};border-radius:8px;'
            f'font-size:14px;line-height:21px;color:{tx};">{html}</td></tr></table>\n')


def signoff():
    return p(f'Best regards,<br /><strong style="color:{INK};">The {BRAND} team</strong>', 28)


def support_line():
    return p(f'If you have any questions, just reply to this email or write to '
             f'<a href="mailto:{SUPPORT}" style="color:{ACCENT};text-decoration:none;">{SUPPORT}</a> &mdash; we are happy to help.', 24)


def iff(test, then, other=None):
    return f'<ad:if test="#{test}#">' + then + (f'<ad:else>{other}' if other is not None else '') + '</ad:if>'


def greeting(expr='user.FirstName', guard='user'):
    g = p(f'Hello #{expr}#,', 20)
    return iff(guard, g) + '\n' if guard else g


NUMERIC_QUOTA_T = '''<ad:template name="NumericQuota"><ad:if test="#space.Quotas.ContainsKey(quota)#"><ad:if test="#space.Quotas[quota].QuotaAllocatedValue isnot -1#">#space.Quotas[quota].QuotaAllocatedValue#<ad:else>Unlimited</ad:if><ad:else>0</ad:if></ad:template>
'''
BOOLEAN_QUOTA_T = '''<ad:template name="BooleanQuota"><ad:if test="#space.Quotas.ContainsKey(quota)#"><ad:if test="#space.Quotas[quota].QuotaAllocatedValue isnot 0#">Enabled<ad:else>Disabled</ad:if><ad:else>Disabled</ad:if></ad:template>
'''


def nq(quota, space=None):
    s = f' space="#{space}#"' if space else ''
    return f'<ad:NumericQuota{s} quota="{quota}" />'


def bq(quota):
    return f'<ad:BooleanQuota quota="{quota}" />'


def credentials(user_expr='user', pw_label='Password', show_pw=True):
    rows = [('Control panel', link(PANEL)), ('Username', mono(f'#{user_expr}.Username#'))]
    if show_pw:
        rows.append((pw_label, mono(f'#{user_expr}.Password#')))
    return kv(rows)


# =============================================================== letters ==
T = {}   # SettingsName -> dict(subject, html, text)

# ---------------------------------------------------------------- account summary
body = iff('Signup',
    greeting(guard=None)
    + p('Your hosting account has been created. Below are your sign-in details and an overview of the hosting spaces on your account.')
    + h2('Sign in to your control panel')
    + credentials()
    + button(PANEL, 'Open control panel')
    + callout('<strong>Keep your account safe:</strong> change this password after your first sign-in and never share it by email.', 'warn'),
    greeting(guard=None)
    + p('Here is an up-to-date overview of your hosting account and the hosting spaces it contains.')
    + kv([('Username', mono('#user.Username#')), ('Control panel', link(PANEL))])) + '\n'
body += h2('Your hosting spaces')
body += p('The following hosting spaces are set up under your account:', 0)
body += ('<ad:foreach collection="#Spaces#" var="Space" index="i">\n'
         + h3('#Space.PackageName#')
         + kv([('Hosting plan', iff('not(isnull(Plans[Space.PlanId]))', '#Plans[Space.PlanId].PlanName#', 'System')),
               iff('not(isnull(Plans[Space.PlanId]))',
                   kv_row('Purchase date', '#Space.PurchaseDate.ToString("dd MMM yyyy")#')
                   + kv_row('Disk space (MB)', nq('OS.Diskspace', 'SpaceContexts[Space.PackageId]'))
                   + kv_row('Bandwidth (MB / month)', nq('OS.Bandwidth', 'SpaceContexts[Space.PackageId]'))
                   + kv_row('Domains', nq('OS.Domains', 'SpaceContexts[Space.PackageId]'))
                   + kv_row('Sub-domains', nq('OS.SubDomains', 'SpaceContexts[Space.PackageId]'))) + '\n'], 0)
         + '</ad:foreach>\n')
body += iff('Signup', support_line() + signoff()) + '\n'
body += NUMERIC_QUOTA_T
T['AccountSummaryLetter'] = dict(
    subject=f'<ad:if test="#Signup#">Welcome to {BRAND}, #user.FirstName#<ad:else>Your {BRAND} account summary</ad:if>',
    html=page('Account summary', 'Your hosting account details and hosting spaces.', 'Account summary',
              iff('Signup', 'Your hosting account is ready', 'Your account summary'), body))

# ---------------------------------------------------------------- package (space) summary
SQL_GROUPS = [('MsSQL2012', 'SQL Server 2012', True), ('MsSQL2014', 'SQL Server 2014', True), ('MsSQL2016', 'SQL Server 2016', True),
              ('MsSQL2017', 'SQL Server 2017', True), ('MsSQL2019', 'SQL Server 2019', True), ('MsSQL2022', 'SQL Server 2022', True),
              ('MsSQL2025', 'SQL Server 2025', True), ('MySQL5', 'MySQL 5.x', False), ('MySQL8', 'MySQL 8.x', False),
              ('MySQL9', 'MySQL 9.x', False), ('MariaDB', 'MariaDB', False)]

body = iff('Signup',
    greeting(guard=None)
    + p('Your hosting space <strong style="color:' + INK + ';">#space.Package.PackageName#</strong> has been created. Everything you need to get started is summarised below.')
    + h2('Sign in to your control panel')
    + credentials()
    + button(PANEL, 'Open control panel')
    + callout('<strong>Keep your account safe:</strong> change this password after your first sign-in.', 'warn'),
    p('Below is the current summary of the hosting space <strong style="color:' + INK + ';">#space.Package.PackageName#</strong>.', 20)) + '\n'

body += h2('Space overview')
body += kv([('Hosting space', '#space.Package.PackageName#'),
            ('Disk space (MB)', nq('OS.Diskspace')), ('Bandwidth (MB / month)', nq('OS.Bandwidth')),
            ('Domains', nq('OS.Domains')), ('Sub-domains', nq('OS.SubDomains'))], 0)

web = (h2('Web hosting')
       + kv([('Web sites', nq('Web.Sites')), ('ASP.NET', bq('Web.AspNet40')), ('Classic ASP', bq('Web.Asp')),
             ('PHP', bq('Web.Php5')), ('Perl', bq('Web.Perl')), ('CGI-BIN', bq('Web.CgiBin'))], 0)
       + h3('Name servers')
       + p('Point your domain at these name servers in your domain registrar&rsquo;s control panel:', 0, 14)
       + lines('NameServers', 'NameServer', mono('#NameServer#'))
       + callout('DNS changes can take <strong>12&ndash;48 hours</strong> to propagate worldwide. Your sites may not be reachable by name until then.', 'info', 14)
       + h3('Web sites')
       + lines('WebSites', 'WebSite', link('http://#WebSite.Name#'))
       + iff('isnotempty(PreviewDomain)',
             h3('Temporary URL')
             + p('While DNS propagates, open any of your sites through its instant alias:', 0, 14)
             + codebox('http://yourdomain.com.<strong>#PreviewDomain#</strong>')) + '\n'
       + h3('Files location')
       + p('Root folder of this hosting space, and the default root of each web site:', 0, 14)
       + codebox('#PackageRootFolder#<br />#PackageRootFolder#\\yourdomain.com\\wwwroot'))
body += iff('space.Groups.ContainsKey("Web")', web) + '\n'

ftp = (h2('FTP')
       + kv([('FTP accounts', nq('FTP.Accounts')), ('FTP server', link('ftp://#FtpIP#')), ('Host name', mono('ftp.yourdomain.com'))], 0)
       + iff('isnotempty(PreviewDomain)', small('During DNS propagation you can also connect to ' + mono('ftp.yourdomain.com.#PreviewDomain#') + '.')) + '\n'
       + h3('FTP accounts')
       + grid(['Username', iff('Signup', f'<th align="left" style="padding:10px 14px;background:{SOFT};border-bottom:1px solid {LINE};font-size:11px;line-height:16px;font-weight:700;letter-spacing:.6px;text-transform:uppercase;color:{MUTED};">Password</th>'), 'Folder'],
              [mono('#FtpAcocunt.Name#'),
               iff('Signup', f'<td valign="top" style="padding:11px 14px;border-top:1px solid {LINE};font-size:14px;line-height:20px;color:{INK};">' + mono('#FtpAcocunt.Password#') + '</td>'),
               mono('#FtpAcocunt.Folder#')],
              ('FtpAccounts', 'FtpAcocunt'), 0))
body += iff('space.Groups.ContainsKey("FTP")', ftp) + '\n'

mail = (h2('E-mail')
        + kv([('Mail accounts', nq('Mail.Accounts')), ('Forwardings', nq('Mail.Forwardings')),
              ('Groups (aliases)', nq('Mail.Groups')), ('Mailing lists', nq('Mail.Lists')),
              ('Mail server IP', mono('#MailRecords[0].ExternalIP#')), ('POP3 / IMAP / SMTP host', mono('mail.yourdomain.com'))], 0)
        + iff('isnotempty(PreviewDomain)', small('During DNS propagation use ' + mono('mail.yourdomain.com.#PreviewDomain#') + ' as the server name.')) + '\n'
        + h3('Mail accounts')
        + grid(['E-mail / username', iff('Signup', f'<th align="left" style="padding:10px 14px;background:{SOFT};border-bottom:1px solid {LINE};font-size:11px;line-height:16px;font-weight:700;letter-spacing:.6px;text-transform:uppercase;color:{MUTED};">Password</th>')],
               [mono('#MailAccount.Name#'),
                iff('Signup', f'<td valign="top" style="padding:11px 14px;border-top:1px solid {LINE};font-size:14px;line-height:20px;color:{INK};">' + mono('#MailAccount.Password#') + '</td>')],
               ('MailAccounts', 'MailAccount'), 0))
body += iff('space.Groups.ContainsKey("Mail")', mail) + '\n'

body += h2('Databases')
body += p('Create databases and database users under <strong style="color:' + INK + ';">Space Home &rarr; Databases</strong> in the control panel.', 0, 14)
for g, name, mssql in SQL_GROUPS:
    blk = (h3(name)
           + kv([('Databases', nq(f'{g}.Databases')), ('Users', nq(f'{g}.Users')), ('Server address', mono(f'#{g}Address#'))], 0))
    if mssql:
        blk += codebox(f'Server=<strong>#{g}Address#</strong>;Database=yourDatabase;User Id=yourUser;Password=yourPassword;', 8)
    body += iff(f'space.Groups.ContainsKey("{g}")', blk) + '\n'

for g, q, name in [('VPS2012', 'VPS2012', 'Virtual machines (Hyper-V)'), ('Proxmox', 'PROXMOX', 'Virtual machines (Proxmox)')]:
    body += iff(f'space.Groups.ContainsKey("{g}")',
                h2(name) + kv([('CPU cores', nq(f'{q}.CpuNumber')), ('RAM (MB)', nq(f'{q}.Ram')), ('Disk (GB)', nq(f'{q}.Hdd'))], 0)) + '\n'

body += iff('space.Groups.ContainsKey("Statistics")',
            h2('Web statistics') + kv([('Statistics sites', nq('Stats.Sites')), ('Statistics URL', mono('http://stats.yourdomain.com'))], 0)) + '\n'
body += iff('Signup', support_line() + signoff()) + '\n'
body += NUMERIC_QUOTA_T + BOOLEAN_QUOTA_T
T['PackageSummaryLetter'] = dict(
    subject=f'<ad:if test="#Signup#">Your hosting space "#space.Package.PackageName#" is ready<ad:else>Hosting space summary: #space.Package.PackageName#</ad:if>',
    html=page('Hosting space summary', 'Everything you need to start using your hosting space.', 'Hosting space',
              iff('Signup', 'Your hosting space is ready', 'Hosting space summary'), body))

# ---------------------------------------------------------------- password reminder
body = (greeting(guard=None)
        + p('We received a request for your control panel sign-in details. A <strong style="color:' + INK + ';">one-time password</strong> has been generated for you.')
        + credentials(pw_label='One-time password')
        + button(PANEL, 'Sign in now')
        + callout('<strong>Change this password right after you sign in.</strong> If you did not request it, contact us immediately.', 'warn')
        + support_line() + signoff())
T['PasswordReminderLetter'] = dict(
    subject=f'Your {BRAND} sign-in details',
    html=page('Password reminder', 'Your one-time password for the control panel.', 'Security', 'Your sign-in details', body))

# ---------------------------------------------------------------- exchange mailbox setup
body = (iff('Email', p('Hello #Account.DisplayName#,', 20)
            + p(f'Your Microsoft Exchange mailbox is ready. Thank you for choosing {BRAND} for hosted e-mail &mdash; here is how to connect.')) + '\n'
        + iff('not(PMM)',
              h2('Your mailbox')
              + kv([('Username', mono('#Account.UserPrincipalName#')),
                    ('E-mail address', '#Account.PrimaryEmailAddress#'),
                    iff('PswResetUrl', kv_row('Set your password', link('#PswResetUrl#', 'Create password &rarr;')))], 0)) + '\n'
        + h2('Webmail (Outlook on the web)')
        + p('Read your mail from any browser:', 0, 14)
        + iff('isnotempty(OwaUrl)', button('#OwaUrl#', 'Open webmail', 12), p('Ask your administrator for the webmail address.', 0, 14))
        + h2('Outlook for Windows and Mac')
        + p('Outlook configures itself automatically: choose <strong style="color:' + INK + ';">Add account</strong> and enter your e-mail address and password.', 0, 14)
        + iff('isnotempty(AutodiscoverDomain)', small('Autodiscover is published at ' + mono('#AutodiscoverDomain#') + '.', 8)) + '\n'
        + h2('Phones and tablets (ActiveSync)')
        + kv([('Server', mono('#ActiveSyncServer#')), ('Domain', mono('#SamDomain#')),
              ('Username', mono('#SamUsername#')), ('SSL', '<span style="color:' + OK_TX + ';">Required &mdash; keep it switched on</span>')], 0)
        + h2('DNS for your domain')
        + p('To receive mail for your domain, point its MX records to:', 0, 14)
        + lines('SmtpServers', 'SmtpServer', mono('#SmtpServer#'))
        + h2('Password and account changes')
        + p(f'You can change your password at any time in webmail or in the <a href="{PANEL}" style="color:{ACCENT};text-decoration:none;">control panel</a>, '
            'where you can also update your account details.', 0, 14)
        + iff('Email', support_line() + signoff()) + '\n')
T['ExchangeMailboxSetupLetter'] = dict(
    subject='Your Exchange mailbox is ready - #Account.PrimaryEmailAddress#',
    html=page('Exchange mailbox setup', 'Connection details for your new Exchange mailbox.', 'Hosted Exchange', 'Your mailbox is ready', body))

# ---------------------------------------------------------------- organization user summary
body = (p('Hello #account.DisplayName#,', 20)
        + p('An account has been created for you in <strong style="color:' + INK + ';">#Organization.Name#</strong>. These are your account details:')
        + kv([('Display name', '#account.DisplayName#'),
              ('Sign-in name', mono('#account.UserPrincipalName#')),
              ('E-mail address', '#account.PrimaryEmailAddress#'),
              ('Organization', '#Organization.Name#')])
        + callout('Your administrator will give you your initial password separately. Never share your password by e-mail.', 'info')
        + support_line() + signoff())
T['OrganizationUserSummaryLetter'] = dict(
    subject='Your account in #Organization.Name#',
    html=page('Account details', 'Your new organization account.', 'Organization account', 'Your account is ready', body))

# ---------------------------------------------------------------- enterprise solution report (NOT evaluated!)
body = (p('Hello,', 20)
        + p('Your scheduled <strong>Enterprise Solution report</strong> has been generated.')
        + callout('The report is attached to this e-mail as CSV files (Exchange, SharePoint, Skype for Business / Lync, CRM and organizations &mdash; depending on the options selected in the scheduled task). '
                  'Open them in Excel or any spreadsheet application.', 'info')
        + p('You can change the report contents or schedule under <strong>Space Home &rarr; Scheduled Tasks</strong> in the control panel.', 20, 14)
        + signoff())
T['HostedSoluitonReportSummaryLetter'] = dict(
    subject='Enterprise Solution report',
    html=page('Enterprise Solution report', 'Your scheduled usage report is attached.', 'Scheduled report', 'Enterprise Solution report', body),
    raw=True)

# ---------------------------------------------------------------- VPS summary
def _nic_rows(nic, label):
    td = f'<td valign="top" style="padding:11px 14px;border-top:1px solid {LINE};font-size:14px;line-height:20px;color:{INK};">'
    return (f'<ad:if test="#not(isnull({nic}))#"><ad:foreach collection="#{nic}.IPAddresses#" var="ip" index="i">'
            f'<tr>{td}{label}</td>{td}' + mono('#ip.IPAddress#') + '</td></tr></ad:foreach></ad:if>\n')
NIC_ROWS = _nic_rows('private_nic', 'Private') + _nic_rows('management_nic', 'Management')
body = (p('Hello #user.FirstName#,', 20)
        + iff('creation', p('Your virtual private server has been created and is ready to use. Here are its details.'),
              p('Here is the current summary of your virtual private server.')) + '\n'
        + h2('Server')
        + kv([('Host name', mono('#vm.Hostname#')),
              ('Operating system', iff('not(isnull(os_template))', '#os_template.Name#', '#vm.OperatingSystemTemplate#')),
              ('CPU cores', '#vm.CpuCores#'), ('RAM (MB)', '#vm.RamSize#'), ('Disk (GB)', '#vm.HddSize[0]#'),
              ('Hosting space', '#space.PackageName#')], 0)
        + iff('creation', h2('Administrator access')
              + kv([('Username', mono('Administrator')), ('Password', mono('#vm.AdministratorPassword#'))], 0)
              + callout('<strong>Change the administrator password after your first sign-in.</strong>', 'warn', 14)) + '\n'
        + h2('Network')
        + grid(['Network', 'IP address'], ['External', mono('#ip.IPAddress#')], ('external_nic.IPAddresses', 'ip'), 0)
            .replace('</tbody>', NIC_ROWS + '</tbody>')
        + p(f'Manage, restart or reinstall the server at any time from the <a href="{PANEL}" style="color:{ACCENT};text-decoration:none;">control panel</a>.', 20, 14)
        + support_line() + signoff())
T['VpsSummaryLetter'] = dict(
    subject='<ad:if test="#creation#">Your VPS #vm.Hostname# is ready<ad:else>VPS summary: #vm.Hostname#</ad:if>',
    html=page('VPS summary', 'Access details for your virtual private server.', 'Virtual private server',
              iff('creation', 'Your server is ready', 'Server summary'), body))

# ---------------------------------------------------------------- domain expiration
body = (greeting()
        + p('The following domains are approaching their expiration date. Renew them in time to avoid any interruption to web sites and e-mail.')
        + grid(['Domain', 'Registrar', 'Customer', 'Expires'],
               ['<strong>#Domain.DomainName#</strong>', '#iif(isnull(Domain.Registrar), "", Domain.Registrar)#', '#Domain.Customer#',
                '<span style="color:' + WARN_TX + ';font-weight:600;white-space:nowrap;">' + '<ad:if test="#isnull(Domain.ExpirationDate)#">-<ad:else>#Domain.ExpirationDate.ToString("dd MMM yyyy")#</ad:if>' + '</span>'],
               ('Domains', 'Domain'))
        + iff('IncludeNonExistenDomains',
              h2('Domains not found at the registry')
              + p('These domains could not be found in the WHOIS database. They may have already expired or been deleted:', 0, 14)
              + grid(['Domain', 'Customer'], ['<strong>#Domain.DomainName#</strong>', '#Domain.Customer#'], ('NonExistenDomains', 'Domain'))) + '\n'
        + support_line() + signoff())
T['DomainExpirationLetter'] = dict(
    subject='Domain expiration notice',
    html=page('Domain expiration', 'Some of your domains expire soon.', 'Domains', 'Domains expiring soon', body))

# ---------------------------------------------------------------- domain lookup (MX / NS)
body = (greeting()
        + p('We detected changes to the MX and NS records of the domains below. Please review them &mdash; unexpected changes can stop web sites or e-mail from working.')
        + '<ad:foreach collection="#Domains#" var="Domain" index="i">\n'
        + h3('#Domain.DomainName#', '#DomainUsers[Domain.PackageId].FirstName# #DomainUsers[Domain.PackageId].LastName#')
        + small('Registrar: #iif(isnull(Domain.Registrar), "-", Domain.Registrar)# &middot; Expires: ' + '<ad:if test="#isnull(Domain.ExpirationDate)#">-<ad:else>#Domain.ExpirationDate.ToString("dd MMM yyyy")#</ad:if>', 0)
        + grid(['DNS server', 'Type', 'Status', 'Old value', 'New value'],
               [mono('#DnsChange.DnsServer#'), '#DnsChange.Type#', '#DnsChange.Status#',
                '<span style="color:' + MUTED + ';">' + mono('#DnsChange.OldRecord.Value#') + '</span>', mono('#DnsChange.NewRecord.Value#')],
               ('Domain.DnsChanges', 'DnsChange'), 10)
        + '</ad:foreach>\n'
        + support_line() + signoff())
body_nc = (greeting()
           + callout('<strong>All clear.</strong> No MX or NS record changes were found for your domains during the last check.', 'ok')
           + support_line() + signoff())
T['DomainLookupLetter'] = dict(
    subject='MX and NS record changes detected',
    html=page('MX and NS changes', 'DNS record changes were detected on your domains.', 'DNS monitor', 'MX and NS changes detected', body),
    nochanges=page('MX and NS changes', 'No DNS record changes were found.', 'DNS monitor', 'No MX or NS changes', body_nc))

# ---------------------------------------------------------------- RDS setup
body = (iff('not(isnull(account))', p('Hello #account.DisplayName#,', 20)) + '\n'
        + p('Remote desktop access has been set up for you in <strong style="color:' + INK + ';">#Organization.Name#</strong>. '
            'You can now sign in to your remote applications and desktops.')
        + iff('not(isnull(account))', kv([('Sign-in name', mono('#account.UserPrincipalName#')), ('Organization', '#Organization.Name#')])) + '\n'
        + h2('How to connect')
        + kv([('Windows', 'Open <strong>Remote Desktop Connection</strong> or the Windows App and sign in with your account.'),
              ('Mac, iOS, Android', 'Install the <strong>Windows App</strong> (Microsoft Remote Desktop) from your app store.'),
              ('Browser', 'Use the web client link provided by your administrator.')], 0)
        + callout('Use your organization password. If you have not set one yet, ask your administrator for a password link.', 'info')
        + support_line() + signoff())
T['RDSSetupLetter'] = dict(
    subject='Your remote desktop access is ready',
    html=page('Remote desktop setup', 'How to connect to your remote desktop.', 'Remote desktop', 'Your remote desktop is ready', body))

# ---------------------------------------------------------------- org user: password expiration
body = (greeting()
        + p('Your password will expire on <strong style="color:' + INK + ';">#user.PasswordExpirationDateTime#</strong>. '
            'Set a new password now to keep access to your mail and applications.')
        + button('#passwordResetLink#', 'Change my password')
        + button_fallback('#passwordResetLink#')
        + support_line() + signoff())
T['UserPasswordExpirationLetter'] = dict(
    subject='Your password expires soon',
    html=page('Password expiration', 'Your password expires soon - change it now.', 'Security', 'Your password expires soon', body, logo=True))

# ---------------------------------------------------------------- org user: password reset link
body = (greeting()
        + p('We received a request to reset the password for your account. Click the button below to choose a new one.')
        + button('#passwordResetLink#', 'Reset password')
        + button_fallback('#passwordResetLink#')
        + callout('Didn&rsquo;t request this? You can safely ignore this e-mail &mdash; your password will not change.', 'info')
        + signoff())
T['UserPasswordResetLetter'] = dict(
    subject='Reset your password',
    html=page('Password reset', 'Use this link to reset your password.', 'Security', 'Reset your password', body, logo=True))

# ---------------------------------------------------------------- org user: reset pincode
body = (greeting()
        + p('We received a request to reset the password for your account. Enter this code to continue:')
        + bigcode('#passwordResetPincode#')
        + small('For your security, do not share this code with anyone. Our staff will never ask for it.', 14)
        + callout('Didn&rsquo;t request this? You can safely ignore this e-mail &mdash; your password will not change.', 'info')
        + signoff())
T['UserPasswordResetPincodeLetter'] = dict(
    subject='Your password reset code',
    html=page('Password reset code', 'Your password reset code is inside.', 'Security', 'Your password reset code', body, logo=True))

# ---------------------------------------------------------------- org user: password request
body = (greeting()
        + p('Your account has been created. To finish setting it up, choose a password using the button below.')
        + button('#passwordResetLink#', 'Create my password')
        + button_fallback('#passwordResetLink#')
        + support_line() + signoff())
T['OrganizationUserPasswordRequestLetter'] = dict(
    subject='Set up the password for your new account',
    html=page('Create your password', 'Choose a password for your new account.', 'Welcome', 'Create your password', body, logo=True))

# ---------------------------------------------------------------- verification code
body = (greeting(guard=None)
        + p('To complete your sign-in, enter this verification code on the device you are signing in from:')
        + bigcode('#verificationCode#')
        + small('This code expires shortly and can only be used once. Never share it with anyone.', 14)
        + callout('Not you? Someone may know your password &mdash; change it as soon as possible.', 'warn')
        + signoff())
T['VerificationCodeLetter'] = dict(
    subject='Your verification code: #verificationCode#',
    html=page('Verification code', 'Your sign-in verification code.', 'Security', 'Your verification code', body))


# ================================================================ output ==
def finalize(name, html, raw=False):
    if raw:
        html = html.replace('##', '#')
    else:
        # sanity: an odd "#" outside ## pairs must belong to a #expr#
        assert not re.search(r'&#\d', html), name + ': numeric entity'
    return html


def sql_lit(s):
    return "N'" + s.replace("'", "''") + "'"


def main():
    sql = ['-- Modern FuseCP mail templates (generated by Tools/MailTemplates/Modern/build.py).',
           '-- Applies to the system templates (UserID = 1). Existing values are overwritten.',
           'SET NOCOUNT ON;', 'DECLARE @u int = 1;', '']

    def upsert(setting, prop, value):
        sql.append(
            f"IF EXISTS (SELECT 1 FROM UserSettings WHERE UserID=@u AND SettingsName=N'{setting}' AND PropertyName=N'{prop}')\n"
            f"  UPDATE UserSettings SET PropertyValue={sql_lit(value)} WHERE UserID=@u AND SettingsName=N'{setting}' AND PropertyName=N'{prop}';\n"
            f"ELSE\n  INSERT INTO UserSettings (UserID, SettingsName, PropertyName, PropertyValue) VALUES (@u, N'{setting}', N'{prop}', {sql_lit(value)});")

    for name, t in T.items():
        html = finalize(name, t['html'], t.get('raw'))
        with open(os.path.join(HERE, name + '.html'), 'w', newline='\r\n') as f:
            f.write(html)
        upsert(name, 'HtmlBody', html.replace('\n', '\r\n'))
        upsert(name, 'Subject', t['subject'])
        if 'nochanges' in t:
            nc = finalize(name, t['nochanges'])
            with open(os.path.join(HERE, name + '.NoChanges.html'), 'w', newline='\r\n') as f:
                f.write(nc)
            upsert(name, 'NoChangesHtmlBody', nc.replace('\n', '\r\n'))
        sql.append('')
    with open(os.path.join(HERE, 'apply-modern-mail-templates.sql'), 'w', encoding='utf-8-sig') as f:
        f.write('\n'.join(sql) + '\n')
    print('wrote', len(T), 'templates')


if __name__ == '__main__':
    main()
