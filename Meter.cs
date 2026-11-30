using System;
using System.Collections.Generic;
using System.Linq;
namespace Sendev.SephiriaDps
{
    internal sealed class Meter
    {
        internal const double Window = 5, EndGrace = 1.5;
        internal readonly struct Reading
        {
            internal readonly uint Id;
            internal readonly string Name;
            internal readonly double Counter;
            internal Reading(uint id, string name, double counter) { Id=id; Name=name; Counter=counter; }
        }
        internal sealed class Row
        {
            internal string Name;
            internal double Counter, Total, Recent;
            internal bool Present;
            internal readonly Queue<(double Time, double Damage)> Hits = new Queue<(double, double)>();
            internal void Clear() { Total = Recent = 0; Hits.Clear(); }
            internal void Trim(double now)
            {
                while (Hits.Count > 0 && Hits.Peek().Time <= now - Window) Recent -= Hits.Dequeue().Damage;
                Recent = Math.Max(0, Recent);
            }
        }
        private readonly Dictionary<uint,Row> players = new Dictionary<uint,Row>();
        private double lastCombat;
        internal bool Active { get; private set; }
        internal bool HasEncounter { get; private set; }
        internal void Reset() { players.Clear(); Active = HasEncounter = false; lastCombat = 0; }
        internal void Update(double now, bool inBattle, IReadOnlyList<Reading> input)
        {
            if (!Active && (inBattle || input.Any(r => players.TryGetValue(r.Id, out var old) && old.Present && !double.IsNaN(r.Counter) && !double.IsInfinity(r.Counter) && r.Counter > old.Counter)))
            {
                foreach (var k in players.Where(p => !p.Value.Present).Select(p=>p.Key).ToArray()) players.Remove(k);
                foreach (var row in players.Values) row.Clear();
                Active = HasEncounter = true;
                lastCombat = now;
            }
            if (inBattle) lastCombat = now;
            foreach (var row in players.Values) row.Present = false;
            bool hit = false;
            foreach (var read in input)
            {
                if (!players.TryGetValue(read.Id, out var row))
                    players.Add(read.Id, row = new Row{Counter=read.Counter});
                row.Name = read.Name;
                row.Present = true;
                if (double.IsNaN(read.Counter) || double.IsInfinity(read.Counter) || read.Counter < 0) continue;
                var delta = read.Counter - row.Counter;
                row.Counter = read.Counter;
                if (!Active || delta <= 0) continue;
                row.Hits.Enqueue((now,delta));
                row.Total += delta;
                row.Recent += delta;
                hit = true;
            }
            if (Active)
            {
                if (hit) lastCombat = now;
                foreach (var row in players.Values) row.Trim(now);
                if (!inBattle && now - lastCombat >= EndGrace) Active=false;
            }
        }
        internal Row[] Rank() => players.OrderByDescending(p=>Score(p.Value))
            .ThenByDescending(p=>p.Value.Total).ThenBy(p=>p.Key)
            .Select(p=>p.Value).Where(r=>r.Total>0 || r.Present).ToArray();
        internal double Score(Row row) => row.Recent / Window;
    }
}