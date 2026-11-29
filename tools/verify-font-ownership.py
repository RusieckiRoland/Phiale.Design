"""Verify that Phiale product styles consume font families owned by Design."""
from pathlib import Path
import json,re,sys
base=Path(__file__).resolve().parents[2]
result={};errors=[]
for name in ['Phiale.Grid','Phiale.Shell','Phiale.FormNavigator','Phiale.Inputs','Phiale.YamlUI']:
 root=base/name/'src';count=0;files=0
 for p in root.rglob('*'):
  if p.suffix not in ('.xaml','.axaml','.cs','.csproj') or any(x in ('bin','obj','wsl_obj','wsl_bin') for x in p.parts):continue
  s=p.read_text(encoding='utf-8-sig');files+=1;count+=s.count('Phiale.Design.Text.Default.FontFamily')
  if p.suffix in ('.xaml','.axaml'):
   if re.search(r'<FontFamily\b',s):errors.append(str(p)+': product must not declare its own font family')
   for match in re.finditer(r'FontFamily\s*=\s*"([^"{][^"]*)"|Property="FontFamily"\s+Value="([^"{][^"]*)"',s):errors.append(str(p)+': literal font family '+str(match.groups()))
  if p.suffix=='.cs' and re.search(r'new\s+FontFamily\(\s*"',s):errors.append(str(p)+': literal FontFamily constructor')
  if p.suffix=='.csproj' and re.search(r'<ProjectReference[^>]*Phiale.Design',s):errors.append(str(p)+': Design must be a NuGet dependency')
 result[name]=dict(files=files,default_role_references=count)
 if not count:errors.append(name+': no Default role consumer found')
report=dict(products=result,errors=errors)
print(json.dumps(report,ensure_ascii=False,indent=2))
if len(sys.argv)>1:Path(sys.argv[1]).write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
if errors:raise SystemExit(1)
