# Adding a module

Modules follow one shape:

```
Runtime/<Module>/Essential.<Module>.asmdef      name: Essential.<Module>
Editor/<Module>/Essential.<Module>.Editor.asmdef  references: Essential.<Module>
```

Two rules keep a module packageable:

1. **Never generate code into the package.** A package installed from git lives in
   `Library/PackageCache` and is read-only. Generated code goes under `Assets` in
   the consuming project.
2. **Never reference generated types from package code.** The package assembly
   cannot see the game's assembly. Pass values across that boundary — strings,
   ints, ScriptableObject references — not generated types.

