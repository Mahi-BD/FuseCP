// Copyright (C) 2025 FuseCP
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
using System.Drawing;
using System.Net;
using System.Web;
using System.Web.Services;
using System.Text;
using System.Diagnostics;
using System.IO;
using System.Drawing.Imaging;
#if NET5_0_OR_GREATER
using System.Runtime.Versioning;
using System.Net.Http;
#endif

namespace FuseCP.Portal
{
    /// <summary>
    /// Summary description for $codebehindclassname$
    /// </summary>
#if NET5_0_OR_GREATER
    [SupportedOSPlatform("windows")]
#endif
    [WebService(Namespace = "http://tempuri.org/")]
    [WebServiceBinding]
    public class ResizeImage : IHttpHandler
    {

        public const string URL = "url";

        public const string WIDTH = "width";

        public const string HEIGHT = "height";

		public const int MaxDownloadAttempts = 5;

		public const int BitmapCacheDurationInSeconds = 900;


        private static bool Abort()
        {
            return false;
        }

        /// <summary>http(s) only, and never a loopback, private, link-local or otherwise internal address.</summary>
        static bool IsPublicHttpUrl(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri)) return false;
            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return false;
            try
            {
                IPAddress[] addresses = IPAddress.TryParse(uri.Host.Trim('[', ']'), out IPAddress literal)
                    ? new[] { literal } : Dns.GetHostAddresses(uri.DnsSafeHost);
                if (addresses.Length == 0) return false;
                foreach (IPAddress a in addresses)
                {
                    IPAddress ip = a.IsIPv4MappedToIPv6 ? a.MapToIPv4() : a;
                    if (IPAddress.IsLoopback(ip)) return false;
                    byte[] b = ip.GetAddressBytes();
                    if (b.Length == 4)
                    {
                        if (b[0] == 0 || b[0] == 10 || b[0] == 127 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) ||
                            (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254) || (b[0] == 100 && b[1] >= 64 && b[1] <= 127) || b[0] >= 224)
                            return false;
                    }
                    else if (ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6Multicast || (b[0] & 0xFE) == 0xFC || ip.Equals(IPAddress.IPv6Any))
                        return false;
                }
                return true;
            }
            catch { return false; }
        }

        public void ProcessRequest(HttpContext context)
        {
            context.Response.Clear();
            context.Response.ContentType = "image/png";

            string imageUrl = context.Request.QueryString[URL];
            // this proxy exists for gallery icons shown to signed-in users: no anonymous use
            if (context.User == null || context.User.Identity == null || !context.User.Identity.IsAuthenticated)
                imageUrl = null;
            if (!string.IsNullOrEmpty(imageUrl))
            {
				// Create decoded version of the image url
				imageUrl = context.Server.UrlDecode(imageUrl);
				if (!IsPublicHttpUrl(imageUrl)) imageUrl = "about:blank";
				//
				Image img = null;

				try
				{
#if NET5_0_OR_GREATER
                    // no redirects (a public URL could bounce to an internal one), short timeout, 5 MB cap
                    using (var handler = new HttpClientHandler { AllowAutoRedirect = false })
                    using (var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10), MaxResponseContentBufferSize = 5 * 1024 * 1024 })
                    {
                        var imageBytes = client.GetByteArrayAsync(imageUrl).GetAwaiter().GetResult();
                        using (var imageStream = new MemoryStream(imageBytes))
                        {
                            img = new Bitmap(imageStream);
                        }
                    }
#else
					WebRequest request = WebRequest.Create(imageUrl);
					WebResponse response = request.GetResponse();
					// Load image stream from the response
                    img = new Bitmap(response.GetResponseStream());
#endif
				}
				catch (Exception ex)
				{
					Trace.TraceError(ex.StackTrace);
				}

                int width = Utils.ParseInt(context.Request.QueryString[WIDTH], 20);
                int height = Utils.ParseInt(context.Request.QueryString[HEIGHT], 20);

                // calculate new size
                int h = (img != null) ? img.Height : height;
                int w = (img != null) ? img.Width : width;
                int b = Math.Max(h, w);
                double per = b > Math.Max(width, height) ? (Math.Max(width, height) * 1.0) / b : 1.0;

                h = (int)(h * per);
                w = (int)(w * per);

                Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                Graphics new_g = Graphics.FromImage(bitmap);
                new_g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                new_g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;

                // draw white background
                SolidBrush brush = new SolidBrush(Color.White);
                new_g.FillRectangle(brush, new Rectangle(0, 0, width, height));
                brush.Dispose();

                if (img != null)
                {
                    // draw image
                    new_g.DrawImage(img, 0, 0, w, h);
                    img.Dispose();
                }

                // emit it to the response stream
                bitmap.Save(context.Response.OutputStream, System.Drawing.Imaging.ImageFormat.Jpeg);

                // clean-up
                bitmap.Dispose();
                new_g.Dispose();

				// set cache info if image was loaded
                if (img != null)
                {
                    context.Response.Cache.SetExpires(DateTime.Now.AddSeconds(BitmapCacheDurationInSeconds));
                    context.Response.Cache.SetCacheability(HttpCacheability.Public);
                    context.Response.Cache.SetValidUntilExpires(true);
                }

                // end response
				context.Response.End();                                               
            }
        }

        public bool IsReusable
        {
            get
            {
                return false;
            }
        }
    }
}
