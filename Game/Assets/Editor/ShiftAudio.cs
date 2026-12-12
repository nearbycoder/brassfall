using UnityEditor;
using UnityEngine;

public sealed class ShiftAudio : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if(!assetPath.StartsWith("Assets/Resources/Sound/"))return;
        var importer=(AudioImporter)assetImporter;
        bool song=assetPath.Contains("/Shift");
        var options=importer.defaultSampleSettings;
        options.loadType=song?AudioClipLoadType.CompressedInMemory:AudioClipLoadType.DecompressOnLoad;
        options.compressionFormat=AudioCompressionFormat.Vorbis;
        options.quality=song?.61f:.73f;
        importer.defaultSampleSettings=options;
        importer.forceToMono=!song;
    }
}
