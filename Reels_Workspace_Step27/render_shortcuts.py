import pathlib,subprocess
w=pathlib.Path(__file__).resolve().parent
seg=w/'segments'
# Separate 36-second ad edit, rearranged from verified clips, then 9-second title card.
parts=[('s00.mp4',3),('s08.mp4',5),('s09.mp4',5),('s10.mp4',5),('s11.mp4',5),('s12.mp4',5),('s14.mp4',4),('s15.mp4',4)]
lines=[]
for i,(name,dur) in enumerate(parts):
 out=seg/f'ad{i:02}.mp4'
 subprocess.run(['ffmpeg','-hide_banner','-loglevel','error','-y','-i',str(seg/name),'-t',str(dur),'-c','copy',str(out)],check=True)
 lines.append(f"file '{out.as_posix()}'")
lines.append(f"file '{(seg/'end.mp4').as_posix()}'")
(seg/'adconcat.txt').write_text('\n'.join(lines),encoding='utf8')
subprocess.run(['ffmpeg','-hide_banner','-loglevel','error','-y','-f','concat','-safe','0','-i',str(seg/'adconcat.txt'),'-c','copy',str(w/'CrownOfFeathers_Reels_Ad_45s_DRAFT.mp4')],check=True)
# 3 second hook clips from authentic dense footage, with claims limited to visual challenge/genre.
for name,caption,source in [('Hook_A_Challenge.mp4','CAN YOU SURVIVE THIS?','s00.mp4'),('Hook_B_Danmaku.mp4','DODGE THE IMPOSSIBLE.','s08.mp4')]:
 vf=f"drawtext=fontfile='press-start.ttf':text='{caption}':fontcolor=white:fontsize=34:borderw=2:bordercolor=black:x=(w-text_w)/2:y=105"
 subprocess.run(['ffmpeg','-hide_banner','-loglevel','error','-y','-i',str(seg/source),'-t','3','-vf',vf,'-an','-c:v','libx264','-preset','veryfast','-crf','20','-pix_fmt','yuv420p','-r','60',str(w/name)],check=True)
