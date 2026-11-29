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
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace FuseCP.EnterpriseServer.Security
{
	/// <summary>
	/// Small in-memory sliding-window counter for doors that had no attempt limit at all
	/// (verification codes, password reminders). Per process; cleared on restart.
	/// </summary>
	public static class AttemptLimiter
	{
		static readonly ConcurrentDictionary<string, Queue<DateTime>> events = new ConcurrentDictionary<string, Queue<DateTime>>(StringComparer.OrdinalIgnoreCase);
		static DateTime lastSweep = DateTime.UtcNow;

		/// <summary>True when <paramref name="key"/> already has <paramref name="max"/> events inside the window.</summary>
		public static bool IsLimited(string key, int max, TimeSpan window)
		{
			if (!events.TryGetValue(key, out var queue)) return false;
			lock (queue)
			{
				Trim(queue, window);
				return queue.Count >= max;
			}
		}

		public static void Record(string key, TimeSpan window)
		{
			Sweep();
			var queue = events.GetOrAdd(key, _ => new Queue<DateTime>());
			lock (queue)
			{
				Trim(queue, window);
				if (queue.Count < 1000) queue.Enqueue(DateTime.UtcNow);
			}
		}

		public static void Reset(string key) => events.TryRemove(key, out _);

		static void Trim(Queue<DateTime> queue, TimeSpan window)
		{
			DateTime limit = DateTime.UtcNow - window;
			while (queue.Count > 0 && queue.Peek() < limit) queue.Dequeue();
		}

		// drop idle keys now and then so the table cannot grow without bound
		static void Sweep()
		{
			DateTime now = DateTime.UtcNow;
			if (now - lastSweep < TimeSpan.FromMinutes(10)) return;
			lastSweep = now;
			foreach (var item in events)
			{
				bool empty;
				lock (item.Value) { Trim(item.Value, TimeSpan.FromHours(1)); empty = item.Value.Count == 0; }
				if (empty) events.TryRemove(item.Key, out _);
			}
		}
	}
}
