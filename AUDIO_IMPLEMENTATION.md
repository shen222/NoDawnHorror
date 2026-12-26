# Adaptive horror audio

MainGame uses **Adaptive Horror Audio** in the Hierarchy. Select it to adjust the overall and individual track volumes. The starting mix is deliberately quiet so footsteps, attacks and gunfire remain audible; final listening balance still needs a gameplay review on your speakers/headphones.

- Exploration uses an eight-second room-tone excerpt from the uploaded Still Air recording (24–32 seconds).
- Blood Pool crossfades from ordinary room tone to a 36-second industrial ambience within the map bounds. The Final Hallway cue takes precedence in its own zones. Ordinary enemies keep the current area ambience throughout an encounter.
- For enemies explicitly marked Use Encounter Music, a living enemy within 16 metres on the same floor brings in Closing In. An alerted enemy within 14 metres starts Last Pulse; an engaged enemy remains relevant out to 22 metres.
- For these scored encounters, combat continues while another engaged enemy survives. Defeating the last engaged enemy plays the standalone 36-second Still Air track, then returns to exploration. Escaping a living enemy instead fades out combat after a three-second grace period. A fresh threat interrupts the aftermath.
- The three existing Last Hallway camera zones use Rusted Strings by default. Set **Hallway Version** to **Extended** before entering Play mode to use the other supplied version. Hallway playback resumes after a fight and continues across camera changes.
- Pausing the game pauses these sources. Dialogue/cutscenes soften the mix. Player death fades it out.

Only existing material from the supplied ZIP is used. The five long WAV files are unchanged originals, imported with streaming Vorbis playback. RoomTone_StillAir.wav is a crop of the supplied aftermath recording. No new music was generated. The transition-demo recordings are deliberately excluded because their transitions are already baked in.

Closing In repeats 10–28.5 seconds; Last Pulse repeats 16–135 seconds, skipping its baked proximity introduction. Two sources overlap at loop boundaries; these are crossfaded sections of finished recordings, not newly composed seamless stems. The hallway tracks retain their complete recordings. The controller has a fixed pool of nine sources; inactive layers stop playing after fading away.

The previous looping source named Audio in MainGame is disabled, with its asset retained. Weapon/enemy sound effects and combat behaviour are unchanged apart from read-only awareness information used by this controller.

Verification: controlled MainGame Play-mode checks passed for proximity, combat, two simultaneous enemies, partial/complete kills, escape, different-floor filtering, aftermath interruption/completion, hallway camera continuity, pause/resume, combat loop overlap/wrap and disabling playback. Results are in Temp/AdaptiveAudioVerification.txt. No standalone build or subjective listening review was performed.
