import os
import subprocess
import re

output = subprocess.check_output(["cm", "diff", "sh:4"], text=True)
for line in output.splitlines():
    m = re.match(r'^A "?(.*?)"?$', line)
    if m:
        full_path = m.group(1)
        if "codeandweb.com" in full_path or "Sky" in full_path:
            continue
            
        real_path = full_path
        conflict_m = re.match(r'^\(name_conflict\)_(.+)$', full_path)
        if conflict_m:
            real_path = conflict_m.group(1)
            
        if not re.search(r'\.(prefab|meta|mat|png|asset|cs|anim|controller|tpsheet)$', real_path):
            continue
            
        dir_name = os.path.dirname(real_path)
        if dir_name:
            if os.path.isfile(dir_name):
                os.remove(dir_name)
            os.makedirs(dir_name, exist_ok=True)
            
        print(f"Extracting {real_path}")
        
        escaped_full_path = full_path
        if "(" in full_path:
            cmd = ["cm", "cat", f"rev:{full_path}#sh:4", f"--file={real_path}"]
        else:
            cmd = ["cm", "cat", f"{full_path}@sh:4", f"--file={real_path}"]
            
        subprocess.run(cmd, stderr=subprocess.DEVNULL)
print("Python extraction done")
