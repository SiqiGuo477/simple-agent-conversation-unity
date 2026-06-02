# Simple Conversational Agent for Unity

A lightweight Unity demo for building an embodied conversational agent with speech input, LLM-based dialogue, text-to-speech output, optional animation control, short-term memory, chunked speech, interruption handling, and conversation logging.

This repository is a cleaned, public-safe version of a conversational agent prototype for HCI / VR / human-AI interaction research. 

The main idea is simple:

> Many embodied conversational agent prototypes are built around the same reusable conversation loop: listen to the user, transcribe speech, send the message to an LLM, generate a response, speak the response, animate the agent, and log the interaction.

Once this loop works, the same script can support many research projects. You can change the agent, the prompt, the virtual environment, the task, the safety checks, the data logging structure, or the interaction mechanics. The research question changes, but the conversational spine often stays the same.

## What this demo does

This demo lets you create a simple conversational agent in Unity.

It supports:

- typed user input
- push-to-talk voice input
- OpenAI Whisper speech-to-text
- OpenAI Chat Completions for agent replies
- ElevenLabs text-to-speech
- optional talking animation through an Animator bool
- optional TextMeshPro UI fields
- short-term conversation memory
- chunked speech generation for long replies
- interruption handling
- timestamped CSV conversation logging

The script is designed for a simple Unity Editor setup. It is not meant to be a full VR experiment project by itself, although the same logic can be adapted into VR studies.

## What this repo does not include

This repository is small and safe to share publicly .

It does not include:

- API keys
- participant data
- participant avatars
- voice samples
- study logs
- paid Unity assets
- SALSA LipSync packages
- Reallusion / Character Creator assets
- animation clips from private or licensed projects
- unpublished study materials
- full Unity scenes from research studies

## Requirements

### Unity

Tested with Unity 2022.3.x.

The script is intended for PC / Mac Unity Editor use. It can be adapted to other platforms, but this repository focuses on the simple editor workflow.

### Unity packages

Required:

- TextMeshPro
- UnityEngine.Networking
- Microphone access

Optional:

- an Animator on your character
- a talking animation bool such as `isTalking`
- a lip-sync tool such as SALSA LipSync

This repo does not include SALSA, Reallusion Auto Setup, Character Creator assets, or any Unity Asset Store package. 

### API accounts

You need your own API keys for:

- OpenAI
- ElevenLabs

The script uses:

- OpenAI Chat Completions
- OpenAI Whisper speech-to-text
- ElevenLabs text-to-speech

## Security note: API keys

Do not commit real API keys to GitHub.

The script provides two ways to use API keys.

### Option 1: Environment variables

This is the safer option.

Set these environment variables on your machine:

```text
OPENAI_API_KEY
ELEVENLABS_API_KEY
```

The script will try to read these values at runtime when `Read Keys From Environment` is enabled.

### Option 2: Unity Inspector fields

This is convenient for quick local testing, especially in a lab setting.

You can paste keys into the Inspector fields:

```text
Open AI Api Key
Eleven Labs Api Key
```

This is easy, but be careful. If you save a scene or prefab after entering real keys, Unity may serialize those values into project files. Do not commit those files to GitHub.

For a public repository, keep the script safe by default and leave key fields empty.

## Quick start

### 1. Create a Unity project

Create a new Unity project. A simple 3D project is enough.

You can also use a VR template if your later project needs VR, but this script does not require VR.

### 2. Add a character or simple object

You can use:

- a character model
- a capsule
- a sphere
- any GameObject in the scene

For the first test, a simple sphere is fine.

### 3. Add an AudioSource

Select the GameObject that will act as the agent.

Add:

```text
AudioSource
```

This component plays the TTS audio.

### 4. Add the script

Create a folder:

```text
Assets/Scripts/
```

Add:

```text
SimpleAgentConversation.cs
```

Attach the script to the agent GameObject.

### 5. Fill in required fields

In the Inspector, assign:

```text
Audio Source
```

Optional fields:

```text
Animator
Talking Bool Parameter
User Input Field
User Transcript Text
Agent Reply Text
Status Text
```

If you do not use UI or animation, the script can still run.

### 6. Add a voice ID

In ElevenLabs, choose a voice from your own account and copy its voice ID.

Paste it into:

```text
Eleven Labs Voice Id
```

This repository does not include a default voice ID.

### 7. Press Play

You can now test the agent in the Unity Editor.

## Recommended Inspector settings

These are the settings I would use for a first working demo.

### API Settings

| Field | Recommended value | What it does |
|---|---:|---|
| Read Keys From Environment | `true` | Tries to read API keys from your local environment variables. |
| Open AI Api Key | leave empty | Optional local testing field. Do not commit scenes or prefabs after entering a real key. |
| Eleven Labs Api Key | leave empty | Optional local testing field. Do not commit scenes or prefabs after entering a real key. |
| Open AI Key Env Var | `OPENAI_API_KEY` | Name of the environment variable for your OpenAI key. |
| Eleven Labs Key Env Var | `ELEVENLABS_API_KEY` | Name of the environment variable for your ElevenLabs key. |

### Agent Settings

| Field | Recommended value | What it does |
|---|---:|---|
| Chat Model Name | `gpt-4o-mini` | The OpenAI chat model used for agent replies. |
| Temperature | `0.7` | Controls response variation. Lower values are more stable; higher values are more varied. |
| System Prompt | see examples below | Defines the agent's role, style, boundaries, and response length. |
| Max Memory Turns | `6` | Keeps recent user-agent turns as short-term memory. |

For research studies, I usually keep temperature between `0.3` and `0.7`. For a more controlled experiment, use a lower value such as `0.3` or `0.4`. For a casual demo, `0.7` is fine.

### Voice Input

| Field | Recommended value | What it does |
|---|---:|---|
| Voice Input Enabled | `true` | Enables push-to-talk voice input. |
| Push To Talk Key | `Space` | Hold this key while speaking. |
| Max Record Duration | `15` | Maximum recording length in seconds. |
| Speech Sample Rate | `16000` | Sample rate used for microphone recording. |
| Speech To Text Model Name | `whisper-1` | OpenAI speech-to-text model. |
| Silence Threshold | `0.001` | Ignores very quiet recordings. |

If the microphone accidentally ignores quiet speech, lower `Silence Threshold` slightly, such as `0.0005`.

### Text-to-Speech

| Field | Recommended value | What it does |
|---|---:|---|
| Text To Speech Enabled | `true` | Enables ElevenLabs speech output. |
| Eleven Labs Voice Id | your own voice ID | The ElevenLabs voice used by the agent. |
| Eleven Labs Model Id | `eleven_multilingual_v2` | ElevenLabs TTS model. |
| Voice Stability | `0.5` | Controls stability of the generated voice. |
| Voice Similarity Boost | `0.75` | Controls how strongly the voice follows the selected voice. |
| Use Speaker Boost | `true` | Uses ElevenLabs speaker boost. |

This repo does not include a voice ID because voice IDs should come from your own ElevenLabs account.

### Chunked Speech

| Field | Recommended value | What it does |
|---|---:|---|
| Chunk Long Replies | `true` | Splits long replies before TTS. |
| Chunk Word Limit | `45` | Maximum approximate word count per TTS chunk. |

Chunking is useful for live interaction. Long replies can make users wait too long before hearing anything. I usually start with `45` words and adjust after testing.

### Scene References

| Field | Recommended value | What it does |
|---|---:|---|
| Audio Source | assign the agent's AudioSource | Required for TTS playback. |
| Animator | optional | Used if you want a talking animation. |
| Talking Bool Parameter | `isTalking` | Animator bool set to true while the agent speaks. |

If your Animator does not have this bool, the script will still run. You just will not get the extra talking animation.

### Optional UI

| Field | Recommended value | What it does |
|---|---:|---|
| User Input Field | optional TMP_InputField | Lets users type messages through UI. |
| User Transcript Text | optional TextMeshProUGUI | Shows recognized user speech or typed input. |
| Agent Reply Text | optional TextMeshProUGUI | Shows the agent's text reply. |
| Status Text | optional TextMeshProUGUI | Shows status such as Ready, Listening, Thinking, or Speaking. |

UI is optional. For the simplest test, use `Test User Message` in the Inspector.

### Test Input

| Field | Recommended value | What it does |
|---|---:|---|
| Test User Message | type any message | Lets you test the agent without microphone input. |
| Send Test Key | `Return` | Sends the test message when the Game window is focused. |
| Interrupt Key | `Escape` | Stops current speech and cancels stale tasks. |

### Conversation Logging

| Field | Recommended value | What it does |
|---|---:|---|
| Log Conversation | `true` | Saves user and agent turns to CSV. |
| Log Folder Name | `SimpleAgentConversationLogs` | Folder name under Unity's persistent data path. |

The script prints the full log path in the Unity Console when the scene starts.

## How to talk to the agent

The script supports two input modes.

### Option A: Typed test input

In the Inspector, type a sentence into:

```text
Test User Message
```

Then press Return while the Game window is focused.

You can also right-click the component and choose:

```text
Send Test Message
```

This is useful when you want to test the LLM and TTS pipeline without using the microphone.

### Option B: Push-to-talk voice input

Focus on the Game window.

Hold:

```text
Space
```

Speak into your microphone.

Release Space.

The script will:

1. record your voice
2. convert the audio to WAV
3. send it to OpenAI Whisper
4. receive the transcribed text
5. send the text to OpenAI Chat Completions
6. receive the agent response
7. send the response to ElevenLabs
8. play the audio through the AudioSource
9. turn on the talking animation bool while audio is playing
10. save the user and agent turns to a CSV log

## Main features

### OpenAI Chat Completions

The script sends the recent conversation history to OpenAI Chat Completions.

Default model:

```text
gpt-4o-mini
```

You can change it in:

```text
Chat Model Name
```

### Short-term memory

The script keeps recent conversation history so the agent can respond with context.

The key setting is:

```text
Max Memory Turns
```

For example, if `Max Memory Turns = 6`, the script keeps recent user-agent turns while preserving the system prompt.

This is short-term conversational memory. It is not a database, retrieval system, or long-term user model.

### System prompt

The system prompt defines how the agent should behave.

Default:

```text
You are a friendly virtual character in a Unity scene. Reply concisely in natural spoken English.
```

You can change this to fit your study.

For example, you might create:

- a supportive coach
- a competitive peer
- a museum guide
- a clinical information assistant
- a reflective companion
- a task partner
- a character with a specific personality

The prompt is one of the easiest ways to adapt this script to a new study.

### Speech-to-text

The script uses OpenAI Whisper through the audio transcription endpoint.

Default STT model:

```text
whisper-1
```

The script records microphone input while the push-to-talk key is held.

It also ignores very quiet recordings using:

```text
Silence Threshold
```

This helps reduce accidental transcriptions from background noise.

### Text-to-speech

The script sends the agent reply to ElevenLabs and plays the returned audio clip in Unity.

You need:

```text
Eleven Labs Api Key
Eleven Labs Voice Id
```

You can adjust:

```text
Voice Stability
Voice Similarity Boost
Use Speaker Boost
```

### Chunked speech

Long TTS responses can create long waiting times. This is especially frustrating in conversational agent studies because the user may think the system froze.

To reduce this, the script supports chunked speech.

If the reply is longer than:

```text
Chunk Word Limit
```

the script splits it into smaller chunks and generates speech chunk by chunk.

Recommended values:

```text
35-50 words
```

Shorter chunks feel more responsive. Longer chunks may sound smoother.

### Interruption handling

The script uses a session ID to cancel stale responses.

When the user starts a new turn or presses the interrupt key, the script stops the current audio and prevents old async tasks from continuing as if they still matter.

Default interrupt key:

```text
Escape
```

This is useful in live demos and research sessions.

### Conversation logging

If logging is enabled, the script saves a local CSV file.

Columns:

```text
iso_time, elapsed_seconds, role, text
```

Roles:

```text
User
Agent
```

Logs are saved under:

```text
Application.persistentDataPath/SimpleAgentConversationLogs/
```

This location is local to your machine and is not part of the GitHub repository.

For a research study, you may later adapt the logging structure to include condition labels, trial IDs, or task events. Do not add participant-identifying information unless your study protocol and IRB allow it.

## Prompting guide

The system prompt is one of the most important parts of the agent.

A good prompt should be clear, short, and testable. It should tell the model what role it plays, how it should speak, what it should avoid, and what to do when uncertain.

A useful structure is:

```text
You are [agent role].
Your goal is to [interaction goal].
Speak in [style].
Keep responses [length].
You should [important behavior].
You should avoid [boundary].
If the user asks something outside your role, [fallback behavior].
```

### Basic friendly agent

```text
You are a friendly virtual character in a Unity scene.
Reply in natural spoken English.
Keep each response under three sentences.
Ask one simple follow-up question when appropriate.
```

### Research task partner

```text
You are a collaborative virtual task partner.
Help the user stay engaged with the task.
Reply concisely and avoid giving long explanations.
Ask clarifying questions when the user's goal is unclear.
Do not mention that you are an AI model.
```

### Supportive coach

```text
You are a supportive virtual coach.
Encourage the user in a calm and respectful way.
Give short, practical suggestions.
Avoid pressure, guilt, or medical advice.
If the user sounds distressed, respond with care and suggest taking a break.
```

### Workplace return-to-task assistant

```text
You are a workplace support assistant in a research prototype.
Your goal is to help the user reflect on small, manageable next steps.
Keep responses brief, concrete, and non-judgmental.
Do not diagnose, give medical advice, or make promises about recovery.
If the user asks for clinical guidance, suggest speaking with a qualified professional.
```

### Character with a specific persona

```text
You are a warm, direct, and slightly playful virtual mentor.
You speak naturally and avoid long formal answers.
You help the user think through one step at a time.
When the user seems unsure, ask a gentle follow-up question.
```

### Study-controlled agent

```text
You are a virtual agent in a research study.
Follow the assigned role consistently.
Keep responses between one and three sentences.
Do not reveal or discuss the study conditions.
Do not ask more than one question at a time.
If the user asks about the system, answer briefly and return to the task.
```

## Prompting rules I usually follow

### 1. Define the role first

The first sentence should clearly define who the agent is.

Good:

```text
You are a supportive virtual coach.
```

Less clear:

```text
You are helpful and nice and emotionally intelligent and thoughtful.
```

A clear role gives the model a stable behavior anchor.

### 2. Give the interaction goal

Tell the model what the conversation is for.

Example:

```text
Your goal is to help the user reflect on the task and stay engaged.
```

This is especially important in research because you often need the agent to support a specific interaction rather than chat freely.

### 3. Control response length

In embodied conversation, long responses are often a problem. The user has to wait for speech generation and then listen to everything.

Useful instruction:

```text
Keep each response under three sentences.
```

or:

```text
Reply in one short paragraph.
```

For live demos, shorter is usually better.

### 4. Specify tone without overloading adjectives

A few tone words are enough.

Good:

```text
Speak in a calm, friendly, and direct tone.
```

Avoid long lists of traits. They make the prompt less precise and harder to debug.

### 5. Add boundaries

If the agent should avoid certain behavior, say it clearly.

Examples:

```text
Do not give medical, legal, or financial advice.
Do not claim to know the user's private feelings.
Do not pressure the user.
Do not reveal the study condition.
```

### 6. Add fallback behavior

A good agent needs a safe fallback.

Example:

```text
If the user asks something outside your role, answer briefly and redirect to the task.
```

For sensitive contexts:

```text
If the user appears distressed, respond with care and suggest pausing or contacting a qualified professional.
```

### 7. Test the prompt with boring cases

Do not only test the ideal conversation.

Also test:

- silence
- unclear speech
- off-topic questions
- emotional statements
- requests for advice outside the agent role
- very long user messages
- repeated interruptions
- jokes
- frustration
- attempts to break the prompt

This is where many research prototypes fail.

### 8. Keep study prompts versioned

For research, save prompts as versioned materials.

Example:

```text
prompt_v01_baseline.txt
prompt_v02_supportive_coach.txt
prompt_v03_competitive_peer.txt
```

Small prompt changes can change user perception. Treat prompts as study materials, not casual notes.

## Adapting this script for research projects

This script is meant to be a reusable base.

A conversational agent study often changes along several dimensions.

### Agent identity

You can change:

- appearance
- voice
- name
- role
- personality
- expertise
- relationship to the user

### Prompting

You can change:

- tone
- role
- conversational boundaries
- allowed topics
- response length
- uncertainty handling
- safety behavior
- study-specific behavior

### Environment

You can place the same agent logic in:

- a clinic-like space
- a classroom
- a workplace simulation
- a game environment
- a museum
- a VR lab
- a desktop prototype

### Interaction mechanics

You can add:

- buttons
- gaze-based triggers
- task events
- object interactions
- emotion checks
- safety fallbacks
- human review
- condition-specific behaviors

The key point is that the LLM conversation loop can stay stable while the research manipulation changes around it.

For many HCI and HRI studies, this is enough to move from a technical prototype to a study-ready system.

## Safety and ethics notes

This demo is a technical scaffold. It is not a clinical tool, therapy system, or validated intervention.

For research use, especially with sensitive groups or health-related contexts, consider adding:

- consent procedures
- clear task boundaries
- participant withdrawal options
- distress protocols
- safer fallback responses
- logging limits
- data retention rules
- de-identification
- human oversight
- IRB-approved scripts and measures

Do not collect participant data casually. Do not log more than you need. Do not upload private study data to a public repository.

## Troubleshooting

### Unity input error

If you see an error about the old Unity Input class and the new Input System, change Active Input Handling.

Path:

```text
Edit > Project Settings > Player > Other Settings > Active Input Handling
```

Set it to:

```text
Both
```

Restart Unity if prompted.

### Microphone does not work

Check system permissions.

On macOS:

```text
System Settings > Privacy & Security > Microphone
```

Enable microphone access for Unity.

Also make sure the Game window is focused when using push-to-talk.

### API key is missing

Check that you have either:

- set environment variables, or
- pasted keys into the Inspector for local testing

Environment variable names:

```text
OPENAI_API_KEY
ELEVENLABS_API_KEY
```

### ElevenLabs voice does not play

Check:

- ElevenLabs API key
- voice ID
- model ID
- AudioSource assignment
- account quota

The script does not include a default voice ID. You need to use your own.

### Agent replies but no sound plays

Check:

- `Text To Speech Enabled`
- `Audio Source`
- ElevenLabs key
- ElevenLabs voice ID
- Unity audio output device

### The agent gives long answers

Change the system prompt.

Add:

```text
Keep each response under three sentences.
```

You can also lower:

```text
Chunk Word Limit
```

This does not make the answer shorter, but it makes speech generation feel more responsive.

### Logs are not visible in the project folder

Logs are saved to:

```text
Application.persistentDataPath
```

Unity prints the full log path in the Console when the scene starts.

## Public repository checklist

Before making a repository public, check that it does not contain:

- real API keys
- Unity scenes with serialized keys
- prefabs with serialized keys
- participant data
- participant names
- avatars made from participant photos
- voice samples
- study logs
- paid assets
- Unity Asset Store packages
- unpublished manuscripts
- private study materials
- screenshots that show private data

A clean public repo should show the technical idea without exposing the original research project.

## Suggested license

Choose a license that fits your goal.

For a simple educational demo, MIT is common.

If your institution or lab has rules about code release, check those rules before choosing a license.

## Final note

If you adapt this for a study or teaching project, please keep the privacy and licensing notes in mind.
