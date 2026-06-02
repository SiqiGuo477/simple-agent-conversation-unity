using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

public class SimpleAgentConversation : MonoBehaviour
{
    [Header("API Settings")]
    [SerializeField] private bool readKeysFromEnvironment = true;

    [Tooltip("Optional for local testing. Do not commit scenes or prefabs after entering a real key.")]
    [SerializeField] private string openAIApiKey = "";

    [Tooltip("Optional for local testing. Do not commit scenes or prefabs after entering a real key.")]
    [SerializeField] private string elevenLabsApiKey = "";

    [SerializeField] private string openAIKeyEnvVar = "OPENAI_API_KEY";
    [SerializeField] private string elevenLabsKeyEnvVar = "ELEVENLABS_API_KEY";

    [Header("Agent Settings")]
    [SerializeField] private string chatModelName = "gpt-4o-mini";

    [Range(0f, 2f)]
    [SerializeField] private float temperature = 0.7f;

    [TextArea(3, 8)]
    public string systemPrompt =
        "You are a friendly virtual character in a Unity scene. " +
        "Reply concisely in natural spoken English.";

    [Tooltip("Number of recent user-agent turns to keep in memory. The system prompt is always kept.")]
    [SerializeField] private int maxMemoryTurns = 6;

    [Header("Voice Input")]
    public bool voiceInputEnabled = true;
    public KeyCode pushToTalkKey = KeyCode.Space;
    public float maxRecordDuration = 15f;
    public int speechSampleRate = 16000;

    [SerializeField] private string speechToTextModelName = "whisper-1";

    [Tooltip("Very quiet recordings below this average amplitude are ignored.")]
    [SerializeField] private float silenceThreshold = 0.001f;

    [Header("Text-to-Speech")]
    public bool textToSpeechEnabled = true;

    [Tooltip("Use your own ElevenLabs voice ID. This field is intentionally empty by default.")]
    public string elevenLabsVoiceId = "";

    public string elevenLabsModelId = "eleven_multilingual_v2";

    [Range(0f, 1f)] public float voiceStability = 0.5f;
    [Range(0f, 1f)] public float voiceSimilarityBoost = 0.75f;
    public bool useSpeakerBoost = true;

    [Header("Chunked Speech")]
    public bool chunkLongReplies = true;

    [Tooltip("Long replies are split into chunks before TTS to reduce waiting time.")]
    public int chunkWordLimit = 45;

    [Header("Scene References")]
    public AudioSource audioSource;
    public Animator animator;

    [Tooltip("Optional Animator bool parameter that turns on while the agent is speaking.")]
    public string talkingBoolParameter = "isTalking";

    [Header("Optional UI")]
    public TMP_InputField userInputField;
    public TextMeshProUGUI userTranscriptText;
    public TextMeshProUGUI agentReplyText;
    public TextMeshProUGUI statusText;

    [Header("Test Input")]
    [TextArea] public string testUserMessage;
    public KeyCode sendTestKey = KeyCode.Return;
    public KeyCode interruptKey = KeyCode.Escape;

    [Header("Conversation Logging")]
    public bool logConversation = true;
    public string logFolderName = "SimpleAgentConversationLogs";

    private readonly List<ChatMessage> chatHistory = new List<ChatMessage>();

    private bool hasTalkingBool;
    private int activeSessionId;
    private AudioClip currentRecording;
    private bool isRecording;
    private bool isTranscribing;
    private float recordStartTime;
    private string microphoneDeviceName;
    private string logFilePath;
    private float runtimeStartTime;

    [Serializable]
    private class ChatMessage
    {
        public string role;
        public string content;
    }

    [Serializable]
    private class ChatRequest
    {
        public string model;
        public List<ChatMessage> messages;
        public float temperature;
    }

    [Serializable]
    private class ChatResponseMessage
    {
        public string role;
        public string content;
    }

    [Serializable]
    private class ChatResponseChoice
    {
        public int index;
        public ChatResponseMessage message;
        public string finish_reason;
    }

    [Serializable]
    private class ChatCompletionResponse
    {
        public ChatResponseChoice[] choices;
    }

    [Serializable]
    private class SpeechToTextResponse
    {
        public string text;
    }

    [Serializable]
    private class ElevenLabsVoiceSettings
    {
        public float stability;
        public float similarity_boost;
        public bool use_speaker_boost;
    }

    [Serializable]
    private class ElevenLabsTextToSpeechRequest
    {
        public string text;
        public string model_id;
        public ElevenLabsVoiceSettings voice_settings;
    }

    private void Awake()
    {
        runtimeStartTime = Time.time;

        InitializeChatHistory();
        InitializeSceneReferences();
        InitializeLogging();

        SetStatus("Ready");
    }

    private void Update()
    {
        if (!string.IsNullOrWhiteSpace(testUserMessage) && Input.GetKeyDown(sendTestKey))
        {
            SendTestMessage();
        }

        if (Input.GetKeyDown(interruptKey))
        {
            Interrupt();
        }

        HandlePushToTalk();
    }

    private void OnDestroy()
    {
        if (isRecording)
        {
            Microphone.End(microphoneDeviceName);
        }

        if (audioSource != null)
        {
            audioSource.Stop();
        }
    }

    private void InitializeChatHistory()
    {
        chatHistory.Clear();

        if (!string.IsNullOrWhiteSpace(systemPrompt))
        {
            chatHistory.Add(new ChatMessage
            {
                role = "system",
                content = systemPrompt
            });
        }
    }

    private void InitializeSceneReferences()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        hasTalkingBool = false;

        if (animator == null || string.IsNullOrWhiteSpace(talkingBoolParameter))
        {
            return;
        }

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Bool &&
                parameter.name == talkingBoolParameter)
            {
                hasTalkingBool = true;
                break;
            }
        }
    }

    private void InitializeLogging()
    {
        if (!logConversation)
        {
            return;
        }

        string folderPath = Path.Combine(Application.persistentDataPath, logFolderName);
        Directory.CreateDirectory(folderPath);

        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        logFilePath = Path.Combine(folderPath, $"conversation_{timestamp}.csv");

        File.WriteAllText(
            logFilePath,
            "iso_time,elapsed_seconds,role,text\n",
            Encoding.UTF8
        );

        Debug.Log($"Conversation log will be saved to: {logFilePath}");
    }

    [ContextMenu("Send Test Message")]
    public void SendTestMessage()
    {
        if (string.IsNullOrWhiteSpace(testUserMessage))
        {
            return;
        }

        string message = testUserMessage.Trim();
        testUserMessage = string.Empty;
        HandleUserMessage(message);
    }

    public void HandleUserMessageFromUI()
    {
        if (userInputField == null)
        {
            return;
        }

        string message = userInputField.text;
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        userInputField.text = string.Empty;
        HandleUserMessage(message.Trim());
    }

    public async void HandleUserMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        int sessionId = BeginNewSession();

        SetStatus("Thinking...");
        SetUserTranscript(message);
        LogConversationTurn("User", message);

        chatHistory.Add(new ChatMessage
        {
            role = "user",
            content = message
        });

        TrimMemory();

        string reply = await RequestChatCompletionAsync();

        if (sessionId != activeSessionId || string.IsNullOrWhiteSpace(reply))
        {
            SetStatus("Ready");
            return;
        }

        chatHistory.Add(new ChatMessage
        {
            role = "assistant",
            content = reply
        });

        TrimMemory();

        SetAgentReply(reply);
        LogConversationTurn("Agent", reply);

        await SpeakReplyAsync(reply, sessionId);

        if (sessionId == activeSessionId)
        {
            SetStatus("Ready");
        }
    }

    public void Interrupt()
    {
        activeSessionId++;

        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.clip = null;
        }

        SetTalking(false);

        if (!isRecording && !isTranscribing)
        {
            SetStatus("Ready");
        }
    }

    private int BeginNewSession()
    {
        Interrupt();
        activeSessionId++;
        return activeSessionId;
    }

    private void HandlePushToTalk()
    {
        if (!voiceInputEnabled || isTranscribing)
        {
            return;
        }

        if (Input.GetKeyDown(pushToTalkKey) && !isRecording)
        {
            StartRecording();
        }

        if (Input.GetKeyUp(pushToTalkKey) && isRecording)
        {
            StopRecordingAndTranscribe();
        }

        if (isRecording && Time.time - recordStartTime >= maxRecordDuration)
        {
            StopRecordingAndTranscribe();
        }
    }

    private void StartRecording()
    {
        if (Microphone.devices == null || Microphone.devices.Length == 0)
        {
            Debug.LogWarning("No microphone device is available.");
            return;
        }

        Interrupt();

        isRecording = true;
        isTranscribing = false;
        recordStartTime = Time.time;

        int clipLengthSeconds = Mathf.CeilToInt(maxRecordDuration + 1f);
        currentRecording = Microphone.Start(
            microphoneDeviceName,
            false,
            clipLengthSeconds,
            speechSampleRate
        );

        SetStatus("Listening...");
    }

    private async void StopRecordingAndTranscribe()
    {
        if (!isRecording)
        {
            return;
        }

        isRecording = false;
        isTranscribing = true;
        SetStatus("Transcribing...");

        int samplePosition = Microphone.GetPosition(microphoneDeviceName);
        Microphone.End(microphoneDeviceName);

        if (currentRecording == null || samplePosition <= 0)
        {
            Debug.LogWarning("Recording was empty or too short.");
            isTranscribing = false;
            SetStatus("Ready");
            return;
        }

        int channels = currentRecording.channels;
        float[] fullSamples = new float[currentRecording.samples * channels];
        currentRecording.GetData(fullSamples, 0);

        int sampleCount = samplePosition * channels;
        float[] trimmedSamples = new float[sampleCount];
        Array.Copy(fullSamples, trimmedSamples, sampleCount);

        if (GetAverageAmplitude(trimmedSamples) < silenceThreshold)
        {
            Debug.Log("Recording ignored because it was too quiet.");
            isTranscribing = false;
            SetStatus("Ready");
            return;
        }

        byte[] wavBytes = ConvertToWav(trimmedSamples, channels, speechSampleRate);
        string text = await RequestSpeechToTextAsync(wavBytes);

        isTranscribing = false;

        if (string.IsNullOrWhiteSpace(text))
        {
            SetStatus("Ready");
            return;
        }

        Debug.Log("[STT] " + text);
        HandleUserMessage(text.Trim());
    }

    private async Task<string> RequestSpeechToTextAsync(byte[] wavBytes)
    {
        string key = GetOpenAIKey();

        if (string.IsNullOrWhiteSpace(key))
        {
            Debug.LogWarning("OpenAI API key is missing. Speech-to-text cannot run.");
            return null;
        }

        WWWForm form = new WWWForm();
        form.AddBinaryData("file", wavBytes, "speech.wav", "audio/wav");
        form.AddField("model", string.IsNullOrWhiteSpace(speechToTextModelName) ? "whisper-1" : speechToTextModelName);

        using (UnityWebRequest request = UnityWebRequest.Post("https://api.openai.com/v1/audio/transcriptions", form))
        {
            request.SetRequestHeader("Authorization", $"Bearer {key}");

            UnityWebRequestAsyncOperation operation = request.SendWebRequest();
            while (!operation.isDone)
            {
                await Task.Yield();
            }

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("OpenAI speech-to-text error: " + request.error);
                return null;
            }

            SpeechToTextResponse response =
                JsonUtility.FromJson<SpeechToTextResponse>(request.downloadHandler.text);

            return response != null ? response.text : null;
        }
    }

    private async Task<string> RequestChatCompletionAsync()
    {
        string key = GetOpenAIKey();

        if (string.IsNullOrWhiteSpace(key))
        {
            Debug.LogWarning("OpenAI API key is missing. Chat completion cannot run.");
            return null;
        }

        ChatRequest requestBody = new ChatRequest
        {
            model = string.IsNullOrWhiteSpace(chatModelName) ? "gpt-4o-mini" : chatModelName,
            messages = chatHistory,
            temperature = temperature
        };

        string json = JsonUtility.ToJson(requestBody);

        using (UnityWebRequest request = new UnityWebRequest("https://api.openai.com/v1/chat/completions", "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {key}");

            UnityWebRequestAsyncOperation operation = request.SendWebRequest();
            while (!operation.isDone)
            {
                await Task.Yield();
            }

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("OpenAI chat error: " + request.error);
                return null;
            }

            ChatCompletionResponse response =
                JsonUtility.FromJson<ChatCompletionResponse>(request.downloadHandler.text);

            if (response == null ||
                response.choices == null ||
                response.choices.Length == 0 ||
                response.choices[0].message == null)
            {
                Debug.LogWarning("OpenAI chat response did not contain a valid message.");
                return null;
            }

            return response.choices[0].message.content;
        }
    }

    private async Task SpeakReplyAsync(string reply, int sessionId)
    {
        if (!textToSpeechEnabled || string.IsNullOrWhiteSpace(reply))
        {
            return;
        }

        if (audioSource == null)
        {
            Debug.LogWarning("AudioSource is missing. Text-to-speech audio cannot play.");
            return;
        }

        if (chunkLongReplies && CountWords(reply) > chunkWordLimit)
        {
            List<string> chunks = SplitIntoChunks(reply, chunkWordLimit);

            foreach (string chunk in chunks)
            {
                if (sessionId != activeSessionId)
                {
                    return;
                }

                await SpeakSingleChunkAsync(chunk, sessionId);
            }
        }
        else
        {
            await SpeakSingleChunkAsync(reply, sessionId);
        }
    }

    private async Task SpeakSingleChunkAsync(string text, int sessionId)
    {
        if (sessionId != activeSessionId)
        {
            return;
        }

        SetStatus("Generating speech...");

        AudioClip clip = await RequestElevenLabsClipAsync(text, sessionId);

        if (clip == null || sessionId != activeSessionId)
        {
            return;
        }

        audioSource.clip = clip;
        audioSource.Play();

        SetTalking(true);
        SetStatus("Speaking...");

        while (audioSource.isPlaying)
        {
            if (sessionId != activeSessionId)
            {
                audioSource.Stop();
                audioSource.clip = null;
                break;
            }

            await Task.Delay(50);
        }

        SetTalking(false);
    }

    private async Task<AudioClip> RequestElevenLabsClipAsync(string text, int sessionId)
    {
        string key = GetElevenLabsKey();

        if (string.IsNullOrWhiteSpace(key))
        {
            Debug.LogWarning("ElevenLabs API key is missing. Text-to-speech cannot run.");
            return null;
        }

        if (string.IsNullOrWhiteSpace(elevenLabsVoiceId))
        {
            Debug.LogWarning("ElevenLabs voice ID is missing.");
            return null;
        }

        string modelId = string.IsNullOrWhiteSpace(elevenLabsModelId)
            ? "eleven_multilingual_v2"
            : elevenLabsModelId;

        ElevenLabsTextToSpeechRequest body = new ElevenLabsTextToSpeechRequest
        {
            text = text,
            model_id = modelId,
            voice_settings = new ElevenLabsVoiceSettings
            {
                stability = voiceStability,
                similarity_boost = voiceSimilarityBoost,
                use_speaker_boost = useSpeakerBoost
            }
        };

        string json = JsonUtility.ToJson(body);
        string url = $"https://api.elevenlabs.io/v1/text-to-speech/{elevenLabsVoiceId}";

        using (UnityWebRequest request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerAudioClip(url, AudioType.MPEG);

            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Accept", "audio/mpeg");
            request.SetRequestHeader("xi-api-key", key);

            UnityWebRequestAsyncOperation operation = request.SendWebRequest();
            while (!operation.isDone)
            {
                if (sessionId != activeSessionId)
                {
                    return null;
                }

                await Task.Yield();
            }

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("ElevenLabs text-to-speech error: " + request.error);
                return null;
            }

            return DownloadHandlerAudioClip.GetContent(request);
        }
    }

    private void TrimMemory()
    {
        int maxMessages = Mathf.Max(1, maxMemoryTurns) * 2;
        int systemOffset = HasSystemMessage() ? 1 : 0;

        while (chatHistory.Count - systemOffset > maxMessages)
        {
            chatHistory.RemoveAt(systemOffset);
        }
    }

    private bool HasSystemMessage()
    {
        return chatHistory.Count > 0 && chatHistory[0].role == "system";
    }

    private void SetTalking(bool talking)
    {
        if (animator != null && hasTalkingBool)
        {
            animator.SetBool(talkingBoolParameter, talking);
        }
    }

    private void SetUserTranscript(string text)
    {
        if (userTranscriptText != null)
        {
            userTranscriptText.text = text;
        }
    }

    private void SetAgentReply(string text)
    {
        if (agentReplyText != null)
        {
            agentReplyText.text = text;
        }
    }

    private void SetStatus(string text)
    {
        if (statusText != null)
        {
            statusText.text = text;
        }
    }

    private string GetOpenAIKey()
    {
        return GetApiKey(openAIApiKey, openAIKeyEnvVar);
    }

    private string GetElevenLabsKey()
    {
        return GetApiKey(elevenLabsApiKey, elevenLabsKeyEnvVar);
    }

    private string GetApiKey(string inspectorValue, string environmentVariableName)
    {
        if (!string.IsNullOrWhiteSpace(inspectorValue))
        {
            return inspectorValue.Trim();
        }

        if (!readKeysFromEnvironment || string.IsNullOrWhiteSpace(environmentVariableName))
        {
            return string.Empty;
        }

        string environmentValue = Environment.GetEnvironmentVariable(environmentVariableName);
        return string.IsNullOrWhiteSpace(environmentValue) ? string.Empty : environmentValue.Trim();
    }

    private void LogConversationTurn(string role, string text)
    {
        if (!logConversation || string.IsNullOrWhiteSpace(logFilePath))
        {
            return;
        }

        string line = string.Join(
            ",",
            EscapeCsv(DateTime.Now.ToString("o")),
            EscapeCsv((Time.time - runtimeStartTime).ToString("F3", CultureInfo.InvariantCulture)),
            EscapeCsv(role),
            EscapeCsv(text)
        );

        File.AppendAllText(logFilePath, line + "\n", Encoding.UTF8);
    }

    private static string EscapeCsv(string value)
    {
        value ??= string.Empty;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    private static float GetAverageAmplitude(float[] samples)
    {
        if (samples == null || samples.Length == 0)
        {
            return 0f;
        }

        float sum = 0f;

        for (int i = 0; i < samples.Length; i++)
        {
            sum += Mathf.Abs(samples[i]);
        }

        return sum / samples.Length;
    }

    private static int CountWords(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }

        string[] words = text.Split(
            new[] { ' ', '\n', '\r', '\t' },
            StringSplitOptions.RemoveEmptyEntries
        );

        return words.Length;
    }

    private static List<string> SplitIntoChunks(string text, int wordLimit)
    {
        List<string> chunks = new List<string>();

        if (string.IsNullOrWhiteSpace(text))
        {
            return chunks;
        }

        wordLimit = Mathf.Max(10, wordLimit);
        List<string> sentences = SplitIntoSentences(text);

        StringBuilder currentChunk = new StringBuilder();
        int currentWordCount = 0;

        foreach (string sentence in sentences)
        {
            int sentenceWordCount = CountWords(sentence);

            if (sentenceWordCount > wordLimit)
            {
                AddCurrentChunk(chunks, currentChunk);
                currentWordCount = 0;

                foreach (string smallerChunk in SplitLongSentence(sentence, wordLimit))
                {
                    chunks.Add(smallerChunk);
                }

                continue;
            }

            if (currentWordCount > 0 && currentWordCount + sentenceWordCount > wordLimit)
            {
                AddCurrentChunk(chunks, currentChunk);
                currentWordCount = 0;
            }

            if (currentChunk.Length > 0)
            {
                currentChunk.Append(" ");
            }

            currentChunk.Append(sentence.Trim());
            currentWordCount += sentenceWordCount;
        }

        AddCurrentChunk(chunks, currentChunk);
        return chunks;
    }

    private static List<string> SplitIntoSentences(string text)
    {
        List<string> sentences = new List<string>();
        StringBuilder currentSentence = new StringBuilder();

        foreach (char c in text)
        {
            currentSentence.Append(c);

            if (c == '.' || c == '?' || c == '!' || c == '\n')
            {
                AddCurrentChunk(sentences, currentSentence);
            }
        }

        AddCurrentChunk(sentences, currentSentence);
        return sentences;
    }

    private static List<string> SplitLongSentence(string sentence, int wordLimit)
    {
        List<string> chunks = new List<string>();
        string[] words = sentence.Split(
            new[] { ' ', '\n', '\r', '\t' },
            StringSplitOptions.RemoveEmptyEntries
        );

        StringBuilder currentChunk = new StringBuilder();
        int currentWordCount = 0;

        foreach (string word in words)
        {
            if (currentWordCount >= wordLimit)
            {
                AddCurrentChunk(chunks, currentChunk);
                currentWordCount = 0;
            }

            if (currentChunk.Length > 0)
            {
                currentChunk.Append(" ");
            }

            currentChunk.Append(word);
            currentWordCount++;
        }

        AddCurrentChunk(chunks, currentChunk);
        return chunks;
    }

    private static void AddCurrentChunk(List<string> chunks, StringBuilder currentChunk)
    {
        string chunk = currentChunk.ToString().Trim();

        if (!string.IsNullOrWhiteSpace(chunk))
        {
            chunks.Add(chunk);
        }

        currentChunk.Clear();
    }

    private static byte[] ConvertToWav(float[] samples, int channels, int sampleRate)
    {
        int sampleCount = samples.Length;
        int byteCount = sampleCount * 2;
        const int headerSize = 44;

        byte[] bytes = new byte[headerSize + byteCount];

        WriteAscii(bytes, 0, "RIFF");
        WriteInt32(bytes, 4, headerSize + byteCount - 8);
        WriteAscii(bytes, 8, "WAVE");
        WriteAscii(bytes, 12, "fmt ");
        WriteInt32(bytes, 16, 16);
        WriteInt16(bytes, 20, 1);
        WriteInt16(bytes, 22, (short)channels);
        WriteInt32(bytes, 24, sampleRate);
        WriteInt32(bytes, 28, sampleRate * channels * 2);
        WriteInt16(bytes, 32, (short)(channels * 2));
        WriteInt16(bytes, 34, 16);
        WriteAscii(bytes, 36, "data");
        WriteInt32(bytes, 40, byteCount);

        int offset = headerSize;

        for (int i = 0; i < sampleCount; i++)
        {
            float clamped = Mathf.Clamp(samples[i], -1f, 1f);
            short value = (short)(clamped * short.MaxValue);

            bytes[offset++] = (byte)(value & 0xff);
            bytes[offset++] = (byte)((value >> 8) & 0xff);
        }

        return bytes;
    }

    private static void WriteAscii(byte[] bytes, int offset, string value)
    {
        Encoding.ASCII.GetBytes(value).CopyTo(bytes, offset);
    }

    private static void WriteInt32(byte[] bytes, int offset, int value)
    {
        bytes[offset] = (byte)(value & 0xff);
        bytes[offset + 1] = (byte)((value >> 8) & 0xff);
        bytes[offset + 2] = (byte)((value >> 16) & 0xff);
        bytes[offset + 3] = (byte)((value >> 24) & 0xff);
    }

    private static void WriteInt16(byte[] bytes, int offset, short value)
    {
        bytes[offset] = (byte)(value & 0xff);
        bytes[offset + 1] = (byte)((value >> 8) & 0xff);
    }
}