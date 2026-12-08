using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Volumen")]
    [Range(0f, 1f)] public float volumenMusica = 0.24f;
    [Range(0f, 1f)] public float volumenEfectos = 0.55f;

    public bool Silenciado { get; private set; }

    private AudioSource fuenteMusica;
    private AudioSource fuenteEfectos;
    private AudioSource fuenteMotor;

    private AudioClip clipMusica;
    private AudioClip clipBeep;
    private AudioClip clipGo;
    private AudioClip clipTurbo;
    private AudioClip clipRegalo;
    private AudioClip clipObjeto;
    private AudioClip clipBolaNieve;
    private AudioClip clipGolpe;
    private AudioClip clipVuelta;
    private AudioClip clipVictoria;
    private AudioClip clipMotor;

    private const int SampleRate = 22050;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        fuenteMusica = gameObject.AddComponent<AudioSource>();
        fuenteMusica.loop = true;
        fuenteMusica.playOnAwake = false;
        fuenteMusica.volume = volumenMusica;

        fuenteEfectos = gameObject.AddComponent<AudioSource>();
        fuenteEfectos.playOnAwake = false;
        fuenteEfectos.volume = volumenEfectos;

        fuenteMotor = gameObject.AddComponent<AudioSource>();
        fuenteMotor.loop = true;
        fuenteMotor.playOnAwake = false;
        fuenteMotor.volume = 0f;

        GenerarClipsProcedurales();

        fuenteMusica.clip = clipMusica;
        fuenteMusica.Play();

        fuenteMotor.clip = clipMotor;
        fuenteMotor.Play();
    }

    public void AlternarSilencio()
    {
        Silenciado = !Silenciado;
        AudioListener.volume = Silenciado ? 0f : 1f;
    }

    public void ActualizarMotor(float velocidadNormalizada, bool derrapando, bool activo)
    {
        if (fuenteMotor == null) return;
        if (!activo || Silenciado)
        {
            fuenteMotor.volume = Mathf.Lerp(fuenteMotor.volume, 0f, Time.unscaledDeltaTime * 8f);
            return;
        }

        float volObjetivo = Mathf.Lerp(0.04f, 0.14f, velocidadNormalizada);
        float pitchObjetivo = Mathf.Lerp(0.75f, 1.85f, velocidadNormalizada) + (derrapando ? 0.18f : 0f);
        fuenteMotor.volume = Mathf.Lerp(fuenteMotor.volume, volObjetivo, Time.deltaTime * 8f);
        fuenteMotor.pitch = Mathf.Lerp(fuenteMotor.pitch, pitchObjetivo, Time.deltaTime * 10f);
    }

    public void ReproducirCuentaRegresiva(bool esYa) => Reproducir(esYa ? clipGo : clipBeep, 0.85f);
    public void ReproducirTurbo() => Reproducir(clipTurbo, 0.8f);
    public void ReproducirRegalo() => Reproducir(clipRegalo, 0.7f);
    public void ReproducirObjeto() => Reproducir(clipObjeto, 0.75f);
    public void ReproducirBolaNieve() => Reproducir(clipBolaNieve, 0.7f);
    public void ReproducirGolpe() => Reproducir(clipGolpe, 0.85f);
    public void ReproducirVuelta() => Reproducir(clipVuelta, 0.85f);
    public void ReproducirVictoria() => Reproducir(clipVictoria, 0.9f);

    private void Reproducir(AudioClip clip, float escala = 1f)
    {
        if (Silenciado || clip == null || fuenteEfectos == null) return;
        fuenteEfectos.PlayOneShot(clip, volumenEfectos * escala);
    }

    private void GenerarClipsProcedurales()
    {
        clipBeep = CrearTono("Beep", 440f, 440f, 0.18f, 0.5f, false);
        clipGo = CrearAcorde("Go", new float[] { 587.33f, 880f, 1174.66f }, 0.45f);
        clipTurbo = CrearSweep("Turbo", 260f, 920f, 0.48f, true);
        clipRegalo = CrearArpegio("Regalo", new float[] { 784f, 987.77f, 1174.66f, 1567.98f }, 0.055f);
        clipObjeto = CrearArpegio("Objeto", new float[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.06f);
        clipBolaNieve = CrearSweep("BolaNieve", 720f, 220f, 0.22f, true);
        clipGolpe = CrearSweep("Golpe", 190f, 65f, 0.28f, true);
        clipVuelta = CrearArpegio("Vuelta", new float[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.075f);
        clipVictoria = CrearArpegio("Victoria", new float[] { 523.25f, 659.25f, 783.99f, 1046.5f, 987.77f, 1046.5f, 1318.5f, 1567.98f }, 0.11f);
        clipMotor = CrearMotorLoop();
        clipMusica = CrearMusicaNavidenaLoop();
    }

    private AudioClip CrearTono(string nombre, float fInicio, float fFin, float dur, float amp, bool ruido)
    {
        int muestras = Mathf.Max(1, Mathf.RoundToInt(SampleRate * dur));
        float[] data = new float[muestras];
        float fase = 0f;
        for (int i = 0; i < muestras; i++)
        {
            float t = i / (float)muestras;
            float f = Mathf.Lerp(fInicio, fFin, t);
            fase += 2f * Mathf.PI * f / SampleRate;
            float env = Mathf.Sin(Mathf.Min(1f, t * 14f) * Mathf.PI * 0.5f) * (1f - t);
            float s = Mathf.Sin(fase) * 0.7f + Mathf.Sin(fase * 2f) * 0.25f;
            if (ruido) s += (Random.value * 2f - 1f) * 0.25f;
            data[i] = s * env * amp;
        }
        AudioClip c = AudioClip.Create(nombre, muestras, 1, SampleRate, false);
        c.SetData(data, 0);
        return c;
    }

    private AudioClip CrearSweep(string nombre, float fInicio, float fFin, float dur, bool brillo)
    {
        return CrearTono(nombre, fInicio, fFin, dur, 0.55f, brillo);
    }

    private AudioClip CrearAcorde(string nombre, float[] freqs, float dur)
    {
        int muestras = Mathf.Max(1, Mathf.RoundToInt(SampleRate * dur));
        float[] data = new float[muestras];
        for (int i = 0; i < muestras; i++)
        {
            float t = i / (float)muestras;
            float env = Mathf.Min(1f, t * 25f) * Mathf.Pow(1f - t, 1.2f);
            float sum = 0f;
            for (int k = 0; k < freqs.Length; k++)
            {
                sum += Mathf.Sin(2f * Mathf.PI * freqs[k] * (i / (float)SampleRate));
            }
            data[i] = (sum / freqs.Length) * env * 0.65f;
        }
        AudioClip c = AudioClip.Create(nombre, muestras, 1, SampleRate, false);
        c.SetData(data, 0);
        return c;
    }

    private AudioClip CrearArpegio(string nombre, float[] notas, float pasoDur)
    {
        float durTotal = notas.Length * pasoDur + 0.12f;
        int muestras = Mathf.RoundToInt(SampleRate * durTotal);
        float[] data = new float[muestras];
        for (int n = 0; n < notas.Length; n++)
        {
            int inicio = Mathf.RoundToInt(n * pasoDur * SampleRate);
            int largo = Mathf.RoundToInt((pasoDur * 1.9f) * SampleRate);
            for (int i = 0; i < largo && (inicio + i) < muestras; i++)
            {
                float t = i / (float)largo;
                float env = Mathf.Min(1f, t * 20f) * (1f - t);
                float sec = i / (float)SampleRate;
                float wave = Mathf.Sin(2f * Mathf.PI * notas[n] * sec) * 0.7f
                           + Mathf.Sin(4f * Mathf.PI * notas[n] * sec) * 0.25f;
                data[inicio + i] += wave * env * 0.45f;
            }
        }
        AudioClip c = AudioClip.Create(nombre, muestras, 1, SampleRate, false);
        c.SetData(data, 0);
        return c;
    }

    private AudioClip CrearMotorLoop()
    {
        float dur = 0.5f;
        int muestras = Mathf.RoundToInt(SampleRate * dur);
        float[] data = new float[muestras];
        for (int i = 0; i < muestras; i++)
        {
            float sec = i / (float)SampleRate;
            float baseTone = Mathf.Sin(2f * Mathf.PI * 82f * sec) * 0.45f
                           + Mathf.Sin(2f * Mathf.PI * 164f * sec) * 0.30f
                           + Mathf.Sin(2f * Mathf.PI * 246f * sec) * 0.15f;
            data[i] = baseTone * 0.4f;
        }
        AudioClip c = AudioClip.Create("MotorTrineo", muestras, 1, SampleRate, false);
        c.SetData(data, 0);
        return c;
    }

    private AudioClip CrearMusicaNavidenaLoop()
    {
        // Melodia alegre estilo cascabeles / carrera navidena (16 pasos, ~4.0s loop)
        float[] melodia = new float[] {
            659.25f, 659.25f, 659.25f, 0f,
            659.25f, 659.25f, 659.25f, 0f,
            659.25f, 783.99f, 523.25f, 587.33f,
            659.25f, 0f,      783.99f, 0f,
            698.46f, 698.46f, 698.46f, 698.46f,
            698.46f, 659.25f, 659.25f, 659.25f,
            659.25f, 587.33f, 587.33f, 659.25f,
            587.33f, 0f,      783.99f, 0f
        };
        float[] bajo = new float[] {
            130.81f, 196.00f, 130.81f, 196.00f,
            130.81f, 196.00f, 130.81f, 196.00f,
            130.81f, 196.00f, 130.81f, 146.83f,
            130.81f, 196.00f, 164.81f, 196.00f,
            174.61f, 220.00f, 174.61f, 220.00f,
            130.81f, 196.00f, 130.81f, 196.00f,
            146.83f, 196.00f, 146.83f, 196.00f,
            196.00f, 146.83f, 196.00f, 130.81f
        };

        float paso = 0.22f;
        int totalMuestras = Mathf.RoundToInt(melodia.Length * paso * SampleRate);
        float[] data = new float[totalMuestras];

        for (int p = 0; p < melodia.Length; p++)
        {
            int inicio = Mathf.RoundToInt(p * paso * SampleRate);
            int largo = Mathf.RoundToInt(paso * SampleRate);
            float fMel = melodia[p];
            float fBaj = bajo[p];

            for (int i = 0; i < largo && (inicio + i) < totalMuestras; i++)
            {
                float t = i / (float)largo;
                float sec = i / (float)SampleRate;
                float muestra = 0f;

                if (fMel > 0f)
                {
                    float envM = Mathf.Min(1f, t * 28f) * Mathf.Pow(1f - t, 1.3f);
                    // Sonido campana / celesta navidena
                    muestra += (Mathf.Sin(2f * Mathf.PI * fMel * sec) * 0.65f
                              + Mathf.Sin(6f * Mathf.PI * fMel * sec) * 0.18f) * envM * 0.42f;
                }

                float envB = Mathf.Min(1f, t * 18f) * (1f - t * 0.7f);
                muestra += Mathf.Sin(2f * Mathf.PI * fBaj * sec) * envB * 0.26f;

                // Cascabel suave cada 2 pasos
                if (p % 2 == 0 && t < 0.18f)
                {
                    float shimmer = Mathf.Sin(2f * Mathf.PI * 4200f * sec) * Mathf.Sin(2f * Mathf.PI * 5600f * sec);
                    muestra += shimmer * (1f - t / 0.18f) * 0.08f;
                }

                data[inicio + i] = Mathf.Clamp(muestra, -0.9f, 0.9f);
            }
        }

        AudioClip c = AudioClip.Create("MusicaSantaKart", totalMuestras, 1, SampleRate, false);
        c.SetData(data, 0);
        return c;
    }
}
