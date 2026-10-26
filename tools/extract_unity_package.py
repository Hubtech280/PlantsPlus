"""Extract Unity's guid-based package into an isolated visual audit project."""
import pathlib, shutil, sys, tarfile
root=pathlib.Path(sys.argv[2]).resolve()
with tarfile.open(sys.argv[1],"r:gz") as package:
    members={m.name:m for m in package.getmembers()}
    for name, member in members.items():
        if not name.endswith("/pathname"): continue
        relative=package.extractfile(member).read().decode("utf-8").strip()
        target=(root/relative).resolve()
        if not target.is_relative_to(root/"Assets"): raise ValueError(relative)
        prefix=name.rsplit("/",1)[0]
        for suffix,destination in (("asset",target),("asset.meta",pathlib.Path(str(target)+".meta"))):
            source=members.get(prefix+"/"+suffix)
            if source is None or source.isdir(): continue
            destination.parent.mkdir(parents=True,exist_ok=True)
            with package.extractfile(source) as incoming, destination.open("wb") as outgoing: shutil.copyfileobj(incoming,outgoing)
print("Unity essential assets extracted into audit project only")
