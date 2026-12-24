#!/usr/bin/env python3
"""Steps 9.1 to 9.4: writes Core/City/PlaceData.cs (streets, rivals, critics, regulars) from docs/specs/stories/phase9-places.json.
Run from the project folder: python3 tools/gen-places.py"""
import json
d = json.load(open("docs/specs/stories/phase9-places.json", encoding="utf-8"))
PLURAL = {"spaghetti": "Spaghetti", "shoyu_ramen": "Ramen", "fries": "Fries", "burger": "Burgers", "lemonade": "Lemonade", "tacos": "Tacos", "cocoa": "Cocoa", "coffee": "Coffee"}
CARES = {"chat": "Chat", "fast": "FastService", "price": "LowPrices", "quality": "GoodIngredients"}
s = lambda t: json.dumps(t, ensure_ascii=False)
arr = lambda l: "new[] { " + ", ".join(s(x) for x in l) + " }"
mins = lambda t: "%d * 60 + %d" % tuple(int(x) for x in t.split(":"))
out = ['using System;', '', 'namespace Cafe.Core', '{',
       '    /// <summary>Steps 9.1 to 9.4: the new neighbourhoods and the streets of the five cities. Made by tools/gen-places.py from docs/specs/stories/phase9-places.json.',
       '    /// These rows come after the older ones in the catalogue; never change their order (dice depend on it).</summary>',
       '    internal static class PlaceData', '    {', '        public static readonly PlaceDef[] Streets =', '        {']
for p in d["streets"]:
    o = ['Id = ' + s(p["id"])]
    if p["city"] != "home": o.append('City = ' + s(p["city"]))
    if p.get("noThe"): o.append("NoThe = true")
    o.append("UnlockChapters = %d" % p.get("chapters", 7))
    o += ["Fans = " + arr(p["fans"]), "Name = " + s(p["name"]), "RentPerNight = %s" % p["rent"]]
    for k in ("Traffic", "Lunch", "Evening", "Late", "Night", "AfterBars", "Commute", "Weekend", "PriceSense"):
        o.append("%s = %s" % (k, p[k[0].lower() + k[1:]]))
    o += ["Lot = %s" % p["lot"], "Crowd = " + s(p["crowd"]), "GoodFor = " + s(p["goodFor"]), "MapX = %d, MapY = %d" % tuple(p["map"])]
    out.append("            new PlaceDef { " + ", ".join(o) + " },")
out += ['        };', '', '        public static readonly RivalDef[] Rivals =', '        {']
for r in d["rivals"]:
    if isinstance(r["peak"], str): peak = "Peak = %s, PeakWeekends = true" % r["peak"].split()[1]
    else: peak = "PeakFrom = %s, PeakTo = %s, Peak = %s" % (mins(r["peak"][0]), mins(r["peak"][1]), r["peak"][2])
    out.append("            new RivalDef { Id = %s, Shop = %s, Owner = %s, Style = %s, Item = %s, ItemPlural = %s, StartLevel = %s, MinLevel = %s, MaxLevel = %s, Home = %s, %s%sSpots = new[] { new RivalSpot { Street = %s, From = 0, To = 24 * 60, %s } }, Dishes = %s, AnnounceHeadline = %s, AnnounceText = %s }," % (
        s(r["id"]), s(r["shop"]), s(r["owner"]), s(r["style"]), s(r["item"]), s(PLURAL[r["item"]]), *r["level"], r["home"],
        "Fast = true, " if r.get("fast") else "", "Premium = true, " if r.get("premium") else "", s(r["street"]), peak, arr(r["dishes"]), s(r["headline"]), s(r["text"])))
out += ['        };', '', '        public static readonly CriticDef[] Critics =', '        {']
for c in d["critics"]:
    out.append("            new CriticDef { Id = %s, Name = %s, Outlet = %s, Column = %s, Street = %s, City = %s, FromMinute = %s }," % (
        s(c["id"]), s(c["name"]), s(c["outlet"]), s(c["column"]), s(c.get("street", "")), s(c.get("city", "")), mins(c["From"])))
out += ['        };', '', '        public static readonly RegularDef[] Regulars =', '        {']
for i, r in enumerate(d["regulars"]):
    out.append("            new RegularDef { Id = %s, Name = %s, Blurb = %s, Street = %s, ArriveMinute = %s, Cares = Cares.%s, FavSeat = RegularDef.%s, Look = %.3f," % (
        s(r["id"]), s(r["name"]), s(r["blurb"]), s(r["street"]), mins(r["arrives"]), CARES[r["cares"]], "ToGo" if r["seat"] == "togo" else "AnySeat", ((i * 37 + 5) % 100) / 100 + 0.005))
    out.append("                Dishes = %s, Drinks = %s," % (arr(r["dishes"]), arr(r["drinks"])))
    out.append("                Hello = %s, Wish = %s," % (arr(r["hello"]), s(r["wish"])))
    out.append("                Story = %s }," % arr(r["story"]))
out += ['        };', '',
        '        /// <summary>The older rows first, then these.</summary>',
        '        internal static T[] After<T>(T[] old, T[] more)', '        {',
        '            T[] all = new T[old.Length + more.Length];', '            old.CopyTo(all, 0);', '            more.CopyTo(all, old.Length);', '            return all;', '        }', '    }', '}', '']
open("Assets/_Game/Scripts/Core/City/PlaceData.cs", "w", encoding="utf-8").write("\n".join(out))
