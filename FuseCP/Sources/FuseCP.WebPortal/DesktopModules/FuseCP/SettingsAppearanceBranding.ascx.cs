// Copyright (C) 2026 FuseCP
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.

using System;
using System.IO;
using FuseCP.EnterpriseServer;

namespace FuseCP.Portal
{
    public partial class SettingsAppearanceBranding : FuseCPControlBase, IUserSettingsEditorControl
    {
        // Uploaded logos are public files served next to the portal.
        private const string LogoFolder = "~/Uploads/Branding/";
        private const int MaxLogoBytes = 1024 * 1024;

        public void BindSettings(UserSettings settings)
        {
            txtLogoImageURL.Text = settings["LogoImageURL"];
            txtDemoMessage.Text = settings["DemoMessage"];
        }

        public void SaveSettings(UserSettings settings)
        {
            string logoUrl = txtLogoImageURL.Text.Trim();

            if (fileLogo.HasFile)
                logoUrl = SaveUploadedLogo(settings.UserId);

            settings["LogoImageURL"] = logoUrl;
            settings["DemoMessage"] = txtDemoMessage.Text;
        }

        // Validates the upload by content (not by name), stores it under a fresh name
        // and returns the absolute URL, which mail templates can use as #logoUrl#.
        private string SaveUploadedLogo(int userId)
        {
            if (fileLogo.PostedFile.ContentLength > MaxLogoBytes)
                throw new InvalidOperationException("The logo image is larger than 1 MB.");

            byte[] data;
            using (var ms = new MemoryStream())
            {
                fileLogo.FileContent.CopyTo(ms);
                data = ms.ToArray();
            }
            if (data.Length == 0 || data.Length > MaxLogoBytes)
                throw new InvalidOperationException("The logo image is empty or larger than 1 MB.");

            string ext = DetectImageExtension(data);
            if (ext == null)
                throw new InvalidOperationException("The logo must be a PNG, JPG, GIF or WebP image.");

            string folder = Server.MapPath(LogoFolder);
            Directory.CreateDirectory(folder);

            string name = "logo-" + userId + "-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + ext;
            File.WriteAllBytes(Path.Combine(folder, name), data);

            DeletePreviousLogo(folder, txtLogoImageURL.Text);

            var baseUri = new Uri(Request.Url.GetLeftPart(UriPartial.Authority));
            return new Uri(baseUri, ResolveUrl(LogoFolder + name)).ToString();
        }

        private static string DetectImageExtension(byte[] d)
        {
            if (d.Length >= 8 && d[0] == 0x89 && d[1] == 0x50 && d[2] == 0x4E && d[3] == 0x47) return ".png";
            if (d.Length >= 3 && d[0] == 0xFF && d[1] == 0xD8 && d[2] == 0xFF) return ".jpg";
            if (d.Length >= 6 && d[0] == 0x47 && d[1] == 0x49 && d[2] == 0x46 && d[3] == 0x38) return ".gif";
            if (d.Length >= 12 && d[0] == 0x52 && d[1] == 0x49 && d[2] == 0x46 && d[3] == 0x46
                && d[8] == 0x57 && d[9] == 0x45 && d[10] == 0x42 && d[11] == 0x50) return ".webp";
            return null; // SVG and everything else are refused (SVG can carry script)
        }

        // Remove the logo this setting pointed at before, but only if it is one of ours.
        private static void DeletePreviousLogo(string folder, string previousUrl)
        {
            try
            {
                if (string.IsNullOrEmpty(previousUrl)) return;
                string file = Path.GetFileName(new Uri(previousUrl, UriKind.RelativeOrAbsolute).IsAbsoluteUri
                    ? new Uri(previousUrl).AbsolutePath : previousUrl);
                if (string.IsNullOrEmpty(file) || !file.StartsWith("logo-", StringComparison.OrdinalIgnoreCase)) return;
                if (previousUrl.IndexOf("/Uploads/Branding/", StringComparison.OrdinalIgnoreCase) < 0) return;
                string path = Path.Combine(folder, file);
                if (File.Exists(path)) File.Delete(path);
            }
            catch
            {
                // a stale file left behind is harmless
            }
        }
    }
}
