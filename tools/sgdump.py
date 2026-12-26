"""python -I tools/sgdump.py graph [type substring...]: prints the first object of each matching type."""
import json,sys
s=open(sys.argv[1],encoding='utf8').read(); d=json.JSONDecoder(); i=0; seen=set()
while i<len(s):
    while i<len(s) and s[i].isspace(): i+=1
    if i>=len(s): break
    o,i=d.raw_decode(s,i); t=o.get('m_Type','')
    if t in seen or (len(sys.argv)>2 and not any(q in t for q in sys.argv[2:])): continue
    seen.add(t); print(json.dumps(o,separators=(',',':')))
