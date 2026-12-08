A Unityless way to read and write addressables.

Work in progress.

Nightly links:

- https://nightly.link/nesrak1/AddressablesTools/workflows/build-windows/master/addrtool-example-windows.zip
- https://nightly.link/nesrak1/AddressablesTools/workflows/build-ubuntu/master/addrtool-example-ubuntu.zip

Nuget link: https://www.nuget.org/packages/AssetsTools.NET.Addressables

Supported versions:

```
.---------------------------------------------.
| Version      | Read support | Write support |
|--------------|--------------|---------------|
| Json  "v1"   | Yes          | Yes           |
| Json  "v2"   | Yes          | Yes           |
| Json  "v3"   | Yes          | Yes           |
| Binv1        | Yes          | Yes*          |
| Binv1 "v1.1" | Yes          | Yes*          |
| Binv2        | Yes          | Yes           |
| Binv3        | Yes*         | Yes*          |
`---------------------------------------------`

* - This support has not been thoroughly tested 
```

---

To use the "Example" command line app to...

- patch catalog CRCs, run `Example patchcrc path/to/catalog.json` (replace .json with .bin if your game uses .bin)
- search for assets, run `Example searchasset path/to/catalog.json` and then type the key to search for

---

Using AddressablesTools is simple. To read:

```cs
// to load from bundle:
var ccd = AddressablesJsonParser.FromBundle("path/to/file.bundle");
// to load from json catalog:
var ccd = AddressablesJsonParser.FromJsonString(File.ReadAllText("path/to/file.json"));
// to load from binary catalog:
var ccd = AddressablesJsonParser.FromBinaryData(File.ReadAllText("path/to/file.json"));

// then use ccd to read the catalog!

// if you're not sure if the catalog is json or binary:
var fileType = AddressablesCatalogFileParser.GetCatalogFileType(yourFileStream);
```

From there, you can access the `Resources` dictionary which contains a mapping from an object (usually a string or number) to a list of resource locations. For more info on how to parse the Resources dictionary, see the example program.

To write:

```cs
// to save to bundle (original bundle used as a template):
AddressablesCatalogFileParser.ToBundle(ccd, "path/to/file.bundle", "path/to/file.bundle.patched");
// to save to json catalog:
File.WriteAllText("path/to/file.patched", AddressablesCatalogFileParser.ToJsonString(ccd));
// to save to binary catalog:
File.WriteAllBytes("path/to/file.patched", AddressablesCatalogFileParser.ToBinaryData(ccd));
```

In the `searchasset` example below, we can look up an asset string and find all of the bundles that are needed to load it. To do so, we find all keys that contain the substring we're searching for and that have resource locations with a `ProviderId` of `BundledAssetProvider`. After that, we can look up the `Dependency` id back into the `Resources` dictionary to find all of the necessary bundles. In this list, the first item is always the bundle that contains the asset, and all other bundles are dependencies needed by the first bundle.

This can be useful if you want to know what bundles you need to load in order to load an asset in a tool without having to load every bundle in the game.

---

The "Example" program contains two tools: searchasset and patchcrc.

The `searchasset` command takes an argument to the catalog.json or catalog.bundle file. It will then ask you for a string to search for and will display any results that it finds.

The `patchcrc` command also takes an argument to catalog.json or catalog.bundle. It sets the `m_Crc` of all entries to 0, effectively disabling all CRC checks.

---

This software is not sponsored by or affiliated with Unity Technologies or its affiliates. "Unity" is a registered trademark of Unity Technologies or its affiliates in the U.S. and elsewhere.