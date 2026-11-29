namespace YMH219_FlappyBird;

/// <summary>
/// Kısa, yumuşak çan / zil tınısında sesleri bellekte WAV olarak üretir.
/// Harici ses dosyası gerekmez; her nota temel frekans ve iki hafif üst harmonikten oluşur,
/// yumuşak bir girişle başlar ve üstel olarak söner.
/// </summary>
public static class ToneSynth
{
    private const int SampleRate = 44100;

    /// <summary>Bir nota: frekans (Hz), başlangıç zamanı (sn), sönme süresi (sn), ses seviyesi (0..1).</summary>
    public readonly record struct Note(double Frequency, double Start, double Length, double Volume);

    /// <summary>Verilen notaları karıştırıp 16 bit mono WAV dosyası (bayt dizisi) olarak döndürür.</summary>
    public static byte[] Render(params Note[] notes)
    {
        double total = notes.Max(n => n.Start + n.Length) + 0.05;
        int count = (int)(total * SampleRate);
        var mix = new double[count];

        foreach (Note note in notes)
        {
            int start = (int)(note.Start * SampleRate);
            int length = (int)(note.Length * SampleRate);
            for (int i = 0; i < length && start + i < count; i++)
            {
                double t = (double)i / SampleRate;
                double attack = Math.Min(1.0, t / 0.006);            // 6 ms yumuşak giriş (tık sesi olmasın)
                double decay = Math.Exp(-t * 5.0 / note.Length);     // üstel sönme
                double w = 2 * Math.PI * note.Frequency * t;
                double tone = Math.Sin(w)
                              + 0.28 * Math.Sin(2 * w) * Math.Exp(-t * 9)  // parlaklık, çabuk söner
                              + 0.10 * Math.Sin(3 * w) * Math.Exp(-t * 14);
                mix[start + i] += tone * note.Volume * attack * decay;
            }
        }

        return ToWav(mix);
    }

    private static byte[] ToWav(double[] samples)
    {
        // Taşmayı önlemek için yumuşak sınırlama (tanh) uygulanır.
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        int dataSize = samples.Length * 2;

        writer.Write("RIFF"u8.ToArray());
        writer.Write(36 + dataSize);
        writer.Write("WAVE"u8.ToArray());
        writer.Write("fmt "u8.ToArray());
        writer.Write(16);                 // fmt bölümü boyutu
        writer.Write((short)1);           // PCM
        writer.Write((short)1);           // mono
        writer.Write(SampleRate);
        writer.Write(SampleRate * 2);     // bayt / saniye
        writer.Write((short)2);           // blok hizalama
        writer.Write((short)16);          // örnek başına bit
        writer.Write("data"u8.ToArray());
        writer.Write(dataSize);

        foreach (double s in samples)
        {
            writer.Write((short)(Math.Tanh(s) * short.MaxValue * 0.9));
        }

        writer.Flush();
        return stream.ToArray();
    }
}
