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

#if NETCOREAPP
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace FuseCP.EnterpriseServer.Mcp
{
	/// <summary>
	/// Model Context Protocol endpoint (Streamable HTTP transport, JSON responses).
	///
	///   POST {base}/mcp            Authorization: Bearer fcpmcp_...
	///   POST {base}/mcp/{token}    token in the URL, for clients that cannot send headers
	///
	/// Every token is bound to one web site; see <see cref="McpAccessController"/>.
	/// </summary>
	public static class McpServer
	{
		public const string ProtocolVersionLatest = "2025-06-18";
		static readonly string[] SupportedVersions = { "2025-11-25", "2025-06-18", "2025-03-26", "2024-11-05" };
		const int MaxBodyBytes = 24 * 1024 * 1024;

		public static void AddMcp(IServiceCollection services)
		{
			services.AddTransient<IStartupFilter, McpStartupFilter>();
		}

		class McpStartupFilter : IStartupFilter
		{
			public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
			{
				app.Use(async (context, nextMiddleware) =>
				{
					PathString rest;
					if (context.Request.Path.StartsWithSegments("/mcp", StringComparison.OrdinalIgnoreCase, out rest))
						await HandleAsync(context, rest);
					else
						await nextMiddleware();
				});
				next(app);
			};
		}

		static async Task HandleAsync(HttpContext context, PathString rest)
		{
			var response = context.Response;
			response.Headers["Cache-Control"] = "no-store";

			if (HttpMethods.IsOptions(context.Request.Method))
			{
				response.Headers["Allow"] = "POST, OPTIONS";
				response.StatusCode = StatusCodes.Status204NoContent;
				return;
			}
			if (!HttpMethods.IsPost(context.Request.Method))
			{
				// no server-initiated SSE stream; plain GET shows a short hint
				response.Headers["Allow"] = "POST, OPTIONS";
				response.StatusCode = StatusCodes.Status405MethodNotAllowed;
				response.ContentType = "text/plain; charset=utf-8";
				await response.WriteAsync("FuseCP MCP endpoint. Use an MCP client (Streamable HTTP, POST).");
				return;
			}

			string token = ExtractToken(context, rest);
			if (string.IsNullOrEmpty(token))
			{
				await WriteUnauthorized(response, "Missing access token");
				return;
			}

			if (context.Request.ContentLength > MaxBodyBytes)
			{
				response.StatusCode = StatusCodes.Status413PayloadTooLarge;
				return;
			}

			string body;
			using (var reader = new StreamReader(context.Request.Body, Encoding.UTF8))
				body = await reader.ReadToEndAsync();

			JsonNode request;
			try { request = JsonNode.Parse(body); }
			catch (JsonException)
			{
				await WriteJson(response, Error(null, -32700, "Parse error"));
				return;
			}

			// everything below touches the database / providers synchronously and sets
			// Thread.CurrentPrincipal, so run it on one thread from start to end
			int status = 200;
			JsonNode result = await Task.Run<JsonNode>(() =>
			{
				using (var session = new McpSession())
				{
					if (!session.Authenticate(token))
					{
						status = 401;
						return null;
					}
					if (request is JsonArray batch)
					{
						var responses = new JsonArray();
						foreach (var item in batch)
						{
							var r = Dispatch(session, item as JsonObject);
							if (r != null) responses.Add(r);
						}
						return responses.Count > 0 ? responses : null;
					}
					return Dispatch(session, request as JsonObject);
				}
			});

			if (status == 401)
			{
				await WriteUnauthorized(response, "Invalid or revoked access token");
				return;
			}
			if (result == null)
			{
				response.StatusCode = StatusCodes.Status202Accepted; // notifications only
				return;
			}
			await WriteJson(response, result);
		}

		static string ExtractToken(HttpContext context, PathString rest)
		{
			string auth = context.Request.Headers["Authorization"];
			if (!string.IsNullOrEmpty(auth) && auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
				return auth.Substring(7).Trim();

			string header = context.Request.Headers["X-FuseCP-Mcp-Token"];
			if (!string.IsNullOrEmpty(header)) return header.Trim();

			// /mcp/{token}
			string path = rest.HasValue ? rest.Value.Trim('/') : "";
			if (path.StartsWith(McpAccessController.TokenPrefix, StringComparison.Ordinal) && path.IndexOf('/') < 0)
				return path;

			return null;
		}

		static JsonObject Dispatch(McpSession session, JsonObject message)
		{
			if (message == null) return Error(null, -32600, "Invalid Request");

			JsonNode id = message["id"]?.DeepClone();
			string method = (string)message["method"];
			bool isNotification = !message.ContainsKey("id");

			if (method == null)
				return isNotification ? null : Error(id, -32600, "Invalid Request"); // a response sent to us, ignore

			try
			{
				switch (method)
				{
					case "initialize":
						string requested = (string)message["params"]?["protocolVersion"];
						string version = SupportedVersions.Contains(requested) ? requested : ProtocolVersionLatest;
						return Result(id, new JsonObject
						{
							["protocolVersion"] = version,
							["capabilities"] = new JsonObject { ["tools"] = new JsonObject { ["listChanged"] = false } },
							["serverInfo"] = new JsonObject
							{
								["name"] = "fusecp-website",
								["title"] = "FuseCP web site: " + session.SiteName,
								["version"] = typeof(McpServer).Assembly.GetName().Version?.ToString() ?? "1.0"
							},
							["instructions"] = session.Instructions()
						});

					case "ping":
						return Result(id, new JsonObject());

					case "tools/list":
						return Result(id, new JsonObject { ["tools"] = session.ListTools() });

					case "tools/call":
						string name = (string)message["params"]?["name"];
						var args = message["params"]?["arguments"] as JsonObject ?? new JsonObject();
						return Result(id, session.CallTool(name, args));

					case "resources/list":
						return Result(id, new JsonObject { ["resources"] = new JsonArray() });
					case "prompts/list":
						return Result(id, new JsonObject { ["prompts"] = new JsonArray() });

					default:
						if (isNotification) return null; // notifications/initialized, cancelled, ...
						return Error(id, -32601, "Method not found: " + method);
				}
			}
			catch (Exception ex)
			{
				return isNotification ? null : Error(id, -32603, "Internal error: " + ex.Message);
			}
		}

		static JsonObject Result(JsonNode id, JsonNode result) =>
			new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["result"] = result };

		static JsonObject Error(JsonNode id, int code, string message) =>
			new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["error"] = new JsonObject { ["code"] = code, ["message"] = message } };

		static async Task WriteJson(HttpResponse response, JsonNode node)
		{
			response.ContentType = "application/json; charset=utf-8";
			await response.WriteAsync(node.ToJsonString());
		}

		static async Task WriteUnauthorized(HttpResponse response, string message)
		{
			response.StatusCode = StatusCodes.Status401Unauthorized;
			response.Headers["WWW-Authenticate"] = "Bearer realm=\"FuseCP MCP\"";
			await WriteJson(response, Error(null, -32001, message));
		}
	}
}
#endif
