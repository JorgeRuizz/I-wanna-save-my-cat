using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Concentus.Oggfile;
using Concentus.Structs;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Convierte las fuentes Opus en audio que Unity puede empaquetar.</summary>
internal sealed class WalkieTalkieTrackImporter : AssetPostprocessor, IPreprocessBuildWithReport
{
    private const string SourceFolder = "Assets/WalkieTalkieMusic";
    private const string ClipFolder = "Assets/Resources/HeadphoneMusic/FromOpus";

    public int callbackOrder => 0;

    [InitializeOnLoadMethod]
    private static void QueueSync()
    {
        EditorApplication.delayCall -= SyncTracks;
        EditorApplication.delayCall += SyncTracks;
    }

    public void OnPreprocessBuild(BuildReport report) => SyncTracks();

    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (Array.Exists(imported, IsSource) || Array.Exists(deleted, IsSource)
            || Array.Exists(moved, IsSource) || Array.Exists(movedFrom, IsSource))
            QueueSync();
    }

    private static bool IsSource(string path)
    {
        return string.Equals(Path.GetDirectoryName(path)?.Replace('\\', '/'), SourceFolder, StringComparison.Ordinal)
            && string.Equals(Path.GetExtension(path), ".opus", StringComparison.OrdinalIgnoreCase);
    }

    private void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(ClipFolder + "/", StringComparison.Ordinal)) return;

        AudioImporter importer = (AudioImporter)assetImporter;
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.CompressedInMemory;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.65f;
        importer.defaultSampleSettings = settings;
    }

    private static void SyncTracks()
    {
        string[] files = Directory.Exists(SourceFolder) ? Directory.GetFiles(SourceFolder) : Array.Empty<string>();
        string[] sources = Array.FindAll(files, IsSource);
        if (sources.Length == 0 && !Directory.Exists(ClipFolder)) return;

        if (!AssetDatabase.IsValidFolder(ClipFolder))
            AssetDatabase.CreateFolder("Assets/Resources/HeadphoneMusic", "FromOpus");

        HashSet<string> current = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string source in sources)
        {
            string clip = ClipFolder + "/" + Path.GetFileNameWithoutExtension(source) + ".wav";
            if (current.Contains(clip)) continue;

            DateTime timestamp = File.GetLastWriteTimeUtc(source);
            if (File.Exists(clip) && File.GetLastWriteTimeUtc(clip) == timestamp)
            {
                current.Add(clip);
                continue;
            }

            string temporary = Path.GetTempFileName();
            try
            {
                using (FileStream input = File.OpenRead(source))
                using (FileStream output = File.Create(temporary))
                    WalkieTalkieOpusDecoder.WriteWave(input, output);

                File.Copy(temporary, clip, true);
                File.SetLastWriteTimeUtc(clip, timestamp);
                AssetDatabase.ImportAsset(clip, ImportAssetOptions.ForceSynchronousImport);
                current.Add(clip);
            }
            catch (Exception error)
            {
                Debug.LogWarning("Walkie-talkie: no se pudo importar " + Path.GetFileName(source) + ". " + error.Message);
            }
            finally
            {
                File.Delete(temporary);
            }
        }

        foreach (string wave in Directory.GetFiles(ClipFolder, "*.wav"))
        {
            string path = wave.Replace('\\', '/');
            if (!current.Contains(path)) AssetDatabase.DeleteAsset(path);
        }
    }
}

/// <summary>Decodifica por paquetes para preparar un WAV sin guardar toda la canción en memoria.</summary>
internal static class WalkieTalkieOpusDecoder
{
    private const int SampleRate = 48000;
    private const int Channels = 2;

    internal static void WriteWave(Stream input, Stream output)
    {
        int skipFrames = ReadPreSkip(input);
        OpusOggReadStream opus = new OpusOggReadStream(new OpusDecoder(SampleRate, Channels), input);
        long framesLeft = opus.GranuleCount - skipFrames;
        if (framesLeft <= 0) framesLeft = long.MaxValue;

        using (BinaryWriter writer = new BinaryWriter(output, Encoding.ASCII, true))
        {
            const short bytesPerSample = sizeof(short);
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(0);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)Channels);
            writer.Write(SampleRate);
            writer.Write(SampleRate * Channels * bytesPerSample);
            writer.Write((short)(Channels * bytesPerSample));
            writer.Write((short)(8 * bytesPerSample));
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(0);

            while (opus.HasNextPacket && framesLeft > 0)
            {
                short[] packet = opus.DecodeNextPacket();
                if (!string.IsNullOrEmpty(opus.LastError)) throw new InvalidDataException(opus.LastError);
                if (packet == null) continue;

                int packetFrames = packet.Length / Channels;
                int start = Math.Min(packetFrames, skipFrames);
                skipFrames -= start;
                int count = (int)Math.Min(packetFrames - start, framesLeft);
                for (int i = start * Channels; i < (start + count) * Channels; i++)
                    writer.Write(packet[i]);
                framesLeft -= count;
            }

            int bytes = checked((int)(output.Position - 44));
            if (bytes <= 0) throw new InvalidDataException("El archivo Opus está vacío o no se pudo decodificar.");
            output.Position = 4;
            writer.Write(bytes + 36);
            output.Position = 40;
            writer.Write(bytes);
        }
    }

    private static int ReadPreSkip(Stream stream)
    {
        using (BinaryReader reader = new BinaryReader(stream, Encoding.ASCII, true))
        {
            if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "OggS")
                throw new InvalidDataException("Se esperaba un archivo Ogg Opus.");

            stream.Position = 26;
            int segmentCount = reader.ReadByte();
            stream.Position = 27 + segmentCount;
            if (Encoding.ASCII.GetString(reader.ReadBytes(8)) != "OpusHead")
                throw new InvalidDataException("El archivo no contiene una pista Opus.");

            reader.ReadByte(); // Versión.
            reader.ReadByte(); // Canales en el archivo fuente.
            int preSkip = reader.ReadUInt16();
            stream.Position = 0;
            return preSkip;
        }
    }
}
