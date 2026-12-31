using Android.App;

// Merged into the app's own manifest, so that apps don't have to know about them.
[assembly: UsesPermission(global::Android.Manifest.Permission.Internet)]
[assembly: UsesPermission(global::Android.Manifest.Permission.AccessNetworkState)]
[assembly: UsesPermission(global::Android.Manifest.Permission.RecordAudio)]
[assembly: UsesPermission(global::Android.Manifest.Permission.ModifyAudioSettings)]
