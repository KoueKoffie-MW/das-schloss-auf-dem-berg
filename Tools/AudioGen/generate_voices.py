"""Generate missing Afrikaans/English voice clips and Mathilda & Owley voice lines
directly into Assets/Resources/Audio/{de,af,en}/ via Gemini 3.8 Flash TTS.

Usage:
    python Tools/AudioGen/generate_voices.py
"""

from __future__ import annotations

import argparse
import base64
import subprocess
import tempfile
from concurrent.futures import ThreadPoolExecutor, as_completed
from pathlib import Path

from google import genai

ROOT = Path(__file__).resolve().parent.parent.parent
AUDIO_DIR = ROOT / "Assets" / "Resources" / "Audio"
TTS_MODEL = "gemini-3.8-flash-tts"
TTS_VOICE = "Aoede"

# 25 missing Afrikaans clips so AF matches all 40 base DE clips
AF_MISSING = {
    "animal_fawn": "Hallo liewe takbokkie! Kom saam met ons!",
    "animal_fox": "Hallo klein jakkalsie! Wil jy saam speel?",
    "animal_hedgehog": "Hallo klein krimpvarkie! Hoe oulik is jy!",
    "animal_squirrel": "Hoe-hoe klein eekhorinkie! Spring jy deur die bome?",
    "bounce": "Hoep! So hoog gespring!",
    "bridge_open": "Joepie! Die reënboogbrug na die kasteel is oop!",
    "butterfly": "Vlieg, klein skoenlappertjie!",
    "celebrate": "Hoera! Al die maatjies hou partytjie in die kasteel op die berg!",
    "day_night": "Kyk net hoe pragtig skyn die lug!",
    "decorate": "O, jou kasteel word al hoe mooier!",
    "dress_2": "Sjoe, hierdie pienk rokkie staan jou pragtig!",
    "frog_ribbit": "Kwaak, kwaak! Hallo klein paddatjie!",
    "hobbi_2": "Hobbi hop van blydskap hoog in die lug!",
    "level_cliffs": "Sjoe, so hoog op die berg! Hier bly die eenhorings!",
    "level_forest": "Kyk daar, Ansunet! Ons is in die diep sprokieswoud!",
    "owl": "Hallo klein uiltjie! Hoe-hoe!",
    "picnic": "Lekker! Tee en koek vir Hobbi en Ansunet!",
    "pour_tea": "Mmmh, lekker towertee vir almal!",
    "rainbow": "Kyk daar, 'n pragtige towerreënboog!",
    "rose_3": "O, hoe heerlik ruik hierdie roos!",
    "rose_4": "Nog 'n pragtige roos! Jy is fantasties!",
    "rose_5": "Hoe mooi blom al die rose!",
    "rose_6": "Skitter, skitter! Weer 'n roos gekry!",
    "stairs_up": "Al hoe hoër op na die kasteel op die berg!",
    "twirl_2": "Wieee! Wat 'n pragtige prinses-dans!",
}

# 25 missing English clips so EN also has 100% parity (zero German fallback)
EN_MISSING = {
    "animal_fawn": "Hello sweet little fawn! Come along with us!",
    "animal_fox": "Hello little fox! Do you want to play together?",
    "animal_hedgehog": "Hello little hedgehog! How cute you are!",
    "animal_squirrel": "Yoo-hoo little squirrel! Are you jumping through the trees?",
    "bounce": "Wheee! What a high jump!",
    "bridge_open": "Yay! The rainbow bridge to the castle is open!",
    "butterfly": "Fly, little butterfly!",
    "celebrate": "Hooray! All our friends are celebrating at the castle on the hill!",
    "day_night": "Look how prettily the sky is glowing!",
    "decorate": "Oh, your castle is getting prettier and prettier!",
    "dress_2": "Wow, that pink dress looks so magical on you!",
    "frog_ribbit": "Ribbit, ribbit! Hello little frog!",
    "hobbi_2": "Hobbi hops way up into the air with joy!",
    "level_cliffs": "Wow, so high up on the mountain! This is where the unicorns live!",
    "level_forest": "Look, Ansunet! We are in the deep fairytale forest!",
    "owl": "Hello little owl! Hoo-hoo!",
    "picnic": "Yummy! Tea and cake for Hobbi and Ansunet!",
    "pour_tea": "Mmm, delicious magic tea for everyone!",
    "rainbow": "Look, a magical rainbow!",
    "rose_3": "Oh, how wonderful this rose smells!",
    "rose_4": "Another beautiful rose! You are amazing!",
    "rose_5": "How lovely all the roses are blooming!",
    "rose_6": "Sparkle, sparkle! You found another rose!",
    "stairs_up": "Higher and higher up to the castle on the hill!",
    "twirl_2": "Wheee! What a lovely princess dance!",
}

# 6 Mathilda & Owley hero-specific lines across all 3 languages (18 clips)
MATHILDA_CLIPS = {
    "de": {
        "welcome_mathilda": "Hallo Mathilda! Komm mit Owley zum Schloss auf dem Berg! Sammle Rosen und rosa Kleider!",
        "rose_2_mathilda": "Toll gemacht, Mathilda!",
        "owley": "Huhu! Owley hat dich ganz doll lieb!",
        "owley_2": "Owley flattert vor Freude ganz hoch in die Luft!",
        "eat_cupcake_mathilda": "Mjam! Das schmeckt Owley und dem Einhorn so lecker!",
        "tuck_bed_mathilda": "Schlaf schön, kleiner Owley! Gute Nacht!",
    },
    "af": {
        "welcome_mathilda": "Hallo Mathilda! Kom saam met Owley na die kasteel op die berg! Maak rose en pienk rokkies bymekaar!",
        "rose_2_mathilda": "Knap gedaan, Mathilda!",
        "owley": "Hoe-hoe! Owley is baie lief vir jou!",
        "owley_2": "Owley fladder van blydskap hoog in die lug!",
        "eat_cupcake_mathilda": "Jammie! Dit smaak so lekker vir Owley en die eenhoring!",
        "tuck_bed_mathilda": "Slaap lekker, klein Owley! Goeie nag!",
    },
    "en": {
        "welcome_mathilda": "Hello Mathilda! Come with Owley to the castle on the hill! Collect roses and pink dresses!",
        "rose_2_mathilda": "Well done, Mathilda!",
        "owley": "Hoo-hoo! Owley loves you so very much!",
        "owley_2": "Owley flutters high into the sky with joy!",
        "eat_cupcake_mathilda": "Yummy! Owley and the unicorn think this tastes so delicious!",
        "tuck_bed_mathilda": "Sleep tight, little Owley! Good night!",
    },
}

LANG_META = {
    "de": {
        "bcp47": "de-DE",
        "style": (
            "warm, cheerful, gentle German children's storybook voice, "
            "playful and encouraging, clear slow pronunciation for a young child"
        ),
    },
    "af": {
        "bcp47": "af-ZA",
        "style": (
            "warm, cheerful, gentle Afrikaans children's storybook voice with authentic natural South African "
            "Afrikaans pronunciation, playful and encouraging, clear slow pronunciation for a young child"
        ),
    },
    "en": {
        "bcp47": "en-US",
        "style": (
            "warm, cheerful, gentle English children's storybook voice, "
            "playful and encouraging, clear slow pronunciation for a young child"
        ),
    },
}

MIME_EXT = {
    "audio/mp3": ".mp3",
    "audio/mpeg": ".mp3",
    "audio/wav": ".wav",
    "audio/x-wav": ".wav",
    "audio/ogg": ".ogg",
    "audio/ogg_opus": ".ogg",
}


def extract_audio(interaction) -> tuple[bytes, str] | None:
    out_audio = getattr(interaction, "output_audio", None)
    if out_audio is not None and getattr(out_audio, "data", None):
        raw = out_audio.data
        data = base64.b64decode(raw) if isinstance(raw, str) else bytes(raw)
        mime = getattr(out_audio, "mime_type", None) or "audio/mp3"
        return data, mime

    steps = getattr(interaction, "steps", None) or []
    for step in reversed(steps):
        if getattr(step, "type", None) == "model_output":
            for part in getattr(step, "content", None) or []:
                if getattr(part, "type", None) == "audio" and getattr(part, "data", None):
                    raw = part.data
                    data = base64.b64decode(raw) if isinstance(raw, str) else bytes(raw)
                    mime = getattr(part, "mime_type", None) or "audio/mp3"
                    return data, mime
    return None


def to_mp3_bytes(data: bytes, ext: str) -> bytes:
    if ext == ".mp3":
        return data
    with tempfile.TemporaryDirectory() as tmpdir:
        in_path = Path(tmpdir) / f"in{ext}"
        out_path = Path(tmpdir) / "out.mp3"
        in_path.write_bytes(data)
        subprocess.run(
            [
                "ffmpeg", "-y", "-loglevel", "error", "-i", str(in_path),
                "-ar", "44100", "-ac", "1", "-codec:a", "libmp3lame", "-b:a", "128k",
                str(out_path),
            ],
            check=True,
        )
        return out_path.read_bytes()


def generate_tts(lang_code: str, key: str, text: str, force: bool) -> str:
    out_dir = AUDIO_DIR / lang_code
    out_dir.mkdir(parents=True, exist_ok=True)
    out_path = out_dir / f"{key}.mp3"

    if out_path.exists() and out_path.stat().st_size > 500 and not force:
        print(f"[TTS] SKIP existing {lang_code}/{out_path.name}", flush=True)
        return str(out_path)

    meta = LANG_META[lang_code]
    bcp47 = meta["bcp47"]
    style = meta["style"]

    client = genai.Client(http_options={"api_version": "v1beta"})
    inp = [
        {
            "type": "user_input",
            "content": [
                {
                    "type": "text",
                    "text": text,
                    "annotations": [{"type": "speech_metadata", "style": style}],
                }
            ],
        }
    ]

    last_err: Exception | None = None
    for voice in (TTS_VOICE, "Kore"):
        for lang_opt in (bcp47, None):
            for mime_req in ("audio/mp3", None):
                try:
                    speech_entry: dict[str, object] = {"voice": voice}
                    if lang_opt is not None:
                        speech_entry["language"] = lang_opt
                    kwargs: dict[str, object] = {
                        "model": TTS_MODEL,
                        "input": inp,
                        "generation_config": {"speech_config": [speech_entry]},
                    }
                    if mime_req is not None:
                        kwargs["response_format"] = {"type": "audio", "mime_type": mime_req}
                    interaction = client.interactions.create(**kwargs)
                    res = extract_audio(interaction)
                    if not res:
                        raise RuntimeError(f"Empty TTS audio (status={getattr(interaction, 'status', '?')})")
                    data, mime = res
                    ext = MIME_EXT.get(mime.split(";")[0].strip().lower(), ".wav")
                    mp3_data = to_mp3_bytes(data, ext)
                    out_path.write_bytes(mp3_data)
                    print(
                        f"[TTS] OK {lang_code}/{out_path.name} ({len(mp3_data)} bytes, {mime} -> mp3, voice={voice}, lang={lang_opt})",
                        flush=True,
                    )
                    return str(out_path)
                except Exception as exc:
                    last_err = exc
                    continue
    raise RuntimeError(f"TTS failed for {lang_code}/{key}: {last_err}")


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--force", action="store_true", help="Regenerate existing audio")
    args = parser.parse_args()

    jobs: list[tuple[str, str, str]] = []
    for k, txt in AF_MISSING.items():
        jobs.append(("af", k, txt))
    for k, txt in EN_MISSING.items():
        jobs.append(("en", k, txt))
    for lang_code, mapping in MATHILDA_CLIPS.items():
        for k, txt in mapping.items():
            jobs.append((lang_code, k, txt))

    print(f"[generate_voices] Processing {len(jobs)} clips with {TTS_MODEL} (voice={TTS_VOICE})...", flush=True)
    errors: list[str] = []
    with ThreadPoolExecutor(max_workers=4) as pool:
        futs = {pool.submit(generate_tts, lang, key, txt, args.force): (lang, key) for lang, key, txt in jobs}
        for fut in as_completed(futs):
            lang, key = futs[fut]
            try:
                fut.result()
            except Exception as exc:
                print(f"[TTS] ERR {lang}/{key}: {exc}", flush=True)
                errors.append(f"{lang}/{key}: {exc}")

    for lang in ("de", "af", "en"):
        count = len(list((AUDIO_DIR / lang).glob("*.mp3")))
        print(f"[SUMMARY] Audio/{lang}: {count} mp3 files", flush=True)

    if errors:
        print(f"[generate_voices] Completed with {len(errors)} error(s).", flush=True)
        return 1
    print("[generate_voices] All clips complete!", flush=True)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
