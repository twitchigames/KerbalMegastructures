"""Writes the version number into everything that shows it. Run by build.sh; the number lives in VERSION."""
import json, os
ROOT=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
v=open(ROOT+'/VERSION').read().strip(); a,b,c=(int(x) for x in v.split('.'))
G=ROOT+'/GameData/Megastructures/'
open(G+'README.txt','w',newline='\r\n').write(open(ROOT+'/tools/release/README.txt').read().replace('@VERSION@',v))
json.dump({"NAME":"Kerbal Megastructures","URL":"https://raw.githubusercontent.com/twitchigames/KerbalMegastructures/main/GameData/Megastructures/Megastructures.version",
  "DOWNLOAD":"https://github.com/twitchigames/KerbalMegastructures/releases","GITHUB":{"USERNAME":"twitchigames","REPOSITORY":"KerbalMegastructures","ALLOW_PRE_RELEASE":True},
  "VERSION":{"MAJOR":a,"MINOR":b,"PATCH":c,"BUILD":0},"KSP_VERSION":{"MAJOR":1,"MINOR":12,"PATCH":5},
  "KSP_VERSION_MIN":{"MAJOR":1,"MINOR":12,"PATCH":0},"KSP_VERSION_MAX":{"MAJOR":1,"MINOR":12,"PATCH":99}},open(G+'Megastructures.version','w'),indent=1)
os.makedirs(ROOT+'/obj',exist_ok=True)
open(ROOT+'/obj/Version.cs','w').write('[assembly: System.Reflection.AssemblyVersion("%s.0")]\n[assembly: System.Reflection.AssemblyFileVersion("%s.0")]\n[assembly: System.Reflection.AssemblyTitle("Kerbal Megastructures")]\n'%(v,v))
README=ROOT+'/README.md'; s=open(README).read(); import re; open(README,'w').write(re.sub(r'Current version: [0-9.]+','Current version: '+v,s))
