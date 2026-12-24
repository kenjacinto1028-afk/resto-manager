"""Fails if the game uses a built-in Unity module that Packages/manifest.json does not list (real Unity then says CS1061 or CS0103).
Runs by itself after `dotnet build tools/UnityTypeCheck`."""
import json, os, re, sys
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
listed = json.load(open(os.path.join(root, 'Packages', 'manifest.json')))['dependencies']
used = set(re.findall(rb'UnityEngine\.(\w+)Module\0', open(sys.argv[1], 'rb').read()))
always = {'Core', 'TextRendering', 'InputLegacy', 'SharedInternals'}   # part of Unity itself, there is no package for these
missing = sorted('com.unity.modules.' + m.lower() for m in (u.decode() for u in used) if m not in always and 'com.unity.modules.' + m.lower() not in listed)
for m in missing: print('modules.py: error UNITY1: Packages/manifest.json lacks "%s": "1.0.0"' % m)
sys.exit(1 if missing else 0)
