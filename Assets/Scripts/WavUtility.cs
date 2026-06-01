using System;
using System.IO;
using UnityEngine;

public static class WavUtility
{
    public static void Save(string filepath, AudioClip clip)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filepath));

        using (FileStream fileStream = new FileStream(filepath, FileMode.Create))
        {
            int samples = clip.samples;
            int channels = clip.channels;
            int frequency = clip.frequency;

            float[] data = new float[samples * channels];
            clip.GetData(data, 0);

            byte[] bytesData = new byte[data.Length * 2];

            for (int i = 0; i < data.Length; i++)
            {
                short value = (short)(data[i] * short.MaxValue);
                BitConverter.GetBytes(value).CopyTo(bytesData, i * 2);
            }

            int byteRate = frequency * channels * 2;

            WriteString(fileStream, "RIFF");
            WriteInt(fileStream, 36 + bytesData.Length);
            WriteString(fileStream, "WAVE");
            WriteString(fileStream, "fmt ");
            WriteInt(fileStream, 16);
            WriteShort(fileStream, 1);
            WriteShort(fileStream, (short)channels);
            WriteInt(fileStream, frequency);
            WriteInt(fileStream, byteRate);
            WriteShort(fileStream, (short)(channels * 2));
            WriteShort(fileStream, 16);
            WriteString(fileStream, "data");
            WriteInt(fileStream, bytesData.Length);
            fileStream.Write(bytesData, 0, bytesData.Length);
        }
    }

    public static AudioClip Load(string filepath)
    {
        byte[] fileBytes = File.ReadAllBytes(filepath);

        int channels = BitConverter.ToInt16(fileBytes, 22);
        int frequency = BitConverter.ToInt32(fileBytes, 24);
        int dataIndex = 44;
        int sampleCount = (fileBytes.Length - dataIndex) / 2;

        float[] data = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            short sample = BitConverter.ToInt16(fileBytes, dataIndex + i * 2);
            data[i] = sample / 32768f;
        }

        AudioClip clip = AudioClip.Create("LoadedVoiceNote", sampleCount / channels, channels, frequency, false);
        clip.SetData(data, 0);

        return clip;
    }

    static void WriteString(FileStream stream, string value)
    {
        byte[] bytes = System.Text.Encoding.ASCII.GetBytes(value);
        stream.Write(bytes, 0, bytes.Length);
    }

    static void WriteInt(FileStream stream, int value)
    {
        byte[] bytes = BitConverter.GetBytes(value);
        stream.Write(bytes, 0, bytes.Length);
    }

    static void WriteShort(FileStream stream, short value)
    {
        byte[] bytes = BitConverter.GetBytes(value);
        stream.Write(bytes, 0, bytes.Length);
    }
}