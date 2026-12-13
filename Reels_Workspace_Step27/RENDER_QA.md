# Step 27F Render QA

FFmpeg rendered the 85.000 s main draft and 45.100 s short draft plus two 3 s hooks. All outputs are 1080x1920, 60 fps, H.264 with an AAC stereo music stream. The main and ad contact sheets are generated alongside outputs.

Automated blackdetect flags the final 9 s of both drafts as near-black because the end card background is #171426. This is an intentional dark end card, though the CTA needs visual inspection. No actual black leader was added. Frozen-frame scan is still incomplete. Fontconfig emitted warnings during text rendering. Vertical crop is based on sampled gameplay field x=300..1110, full height, scaled without stretching to 1080x1440 with 240 px top/bottom bars. HUD is omitted from the primary crop.

Embedded capture audio was omitted to avoid layering unknown recording mix with OST. Original Hime-sama WAV is mixed at 0.48 gain. Hook clips currently have audio streams, but final listening/mix review is pending.
