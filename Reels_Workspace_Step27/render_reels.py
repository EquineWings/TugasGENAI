import csv, os, subprocess, sys, json, pathlib
W=pathlib.Path(__file__).resolve().parent
ROOT=W.parent
SRC=ROOT/"Assets/TrailerProduction"
TMP=W/"segments"
TMP.mkdir(exist_ok=True)
# timeline in, duration, file, source in, caption, spell verified?
shots=[
(0,4,"hime_boss.mp4",18,"ONE HIT COULD CHANGE EVERYTHING.","Crown of a Thousand Feathers"),
(4,4,"stage1_gameplay.mp4",4,"DODGE THE STORM.",""),
(8,5,"stage1_gameplay.mp4",19,"MOVE WITH PRECISION.",""),
(13,4,"stage2_gameplay.mp4",4,"TWO WORLDS.",""),
(17,4,"stage1_gameplay.mp4",26,"MASTER EVERY MOVE.",""),
(21,5,"stage2_gameplay.mp4",13,"THINK FAST.",""),
(26,5,"stage1_gameplay.mp4",2,"FROZEN COURT.",""),
(31,5,"hime_boss.mp4",10,"FACE THE CROWN.",""),
(36,5,"hime_boss.mp4",18,"CROWN OF A THOUSAND FEATHERS.","Crown of a Thousand Feathers"),
(41,5,"stage2_gameplay.mp4",0,"THE CLOCKWORK PASSAGE.",""),
(46,5,"stage2_gameplay.mp4",20,"TIME IS NOT ON YOUR SIDE.",""),
(51,5,"mina_boss.mp4",18,"LADY MINA.",""),
(56,5,"mina_boss.mp4",35,"THE THIRTEENTH HOUR.","The Thirteenth Hour"),
(61,5,"hime_boss.mp4",24,"TWO GUARDIANS.",""),
(66,5,"mina_boss.mp4",37,"TWO WORLDS.","The Thirteenth Hour"),
(71,5,"hime_boss.mp4",14,"ONE WAY FORWARD.",""),
]
# total moving segment 76s. End card is built with native FFmpeg text.
font=W/"press-start.ttf"
if not font.exists():
    font=pathlib.Path("C:/Windows/Fonts/arial.ttf")
rows=[]
for i,(dst,dur,name,srcin,caption,spell) in enumerate(shots):
    inp=SRC/name
    out=TMP/f"s{i:02}.mp4"
    vf=f"crop=810:1080:300:0,scale=1080:1440:flags=neighbor,pad=1080:1920:0:240:color=0x171426,fps=60"
    # Text in the reserved top band, never over the gameplay field.
    safe=caption.replace(":","\\:").replace("'","\\'")
    vf+=f",drawtext=fontfile='press-start.ttf':text='{safe}':fontcolor=0xffe6b0:fontsize=34:borderw=2:bordercolor=0x171426:x=(w-text_w)/2:y=115"
    cmd=["ffmpeg","-hide_banner","-loglevel","error","-y","-ss",str(srcin),"-i",str(inp),"-t",str(dur),"-an","-vf",vf,"-c:v","libx264","-preset","veryfast","-crf","20","-pix_fmt","yuv420p","-r","60",str(out)]
    subprocess.run(cmd,check=True)
    rows.append((dst,dur,name,srcin,caption,spell,out))
with (W/"EDIT_DECISION_LIST.csv").open("w",newline="",encoding="utf-8-sig") as f:
    wr=csv.writer(f);wr.writerow(["source","source_in","source_out","timeline_in","duration","description","verification"])
    for dst,dur,name,si,cap,spell,out in rows: wr.writerow([name,si,si+dur,dst,dur,cap,("Spell card text directly visible: "+spell) if spell else "Gameplay visible; no spell/skill claim"])
# concat moving clips
concat=TMP/"concat.txt"
concat.write_text("".join(f"file '{r[-1].as_posix()}'\n" for r in rows),encoding="utf-8")
subprocess.run(["ffmpeg","-hide_banner","-loglevel","error","-y","-f","concat","-safe","0","-i",str(concat),"-c","copy",str(TMP/"gameplay.mp4")],check=True)
# End card: original text only, no artwork fabricated
end=TMP/"end.mp4"
title="CROWN OF FEATHERS"
subprocess.run(["ffmpeg","-hide_banner","-loglevel","error","-y","-f","lavfi","-i","color=c=0x171426:s=1080x1920:r=60:d=9","-vf",f"drawtext=fontfile='press-start.ttf':text='CROWN OF FEATHERS':fontcolor=0xffe6b0:fontsize=48:x=(w-text_w)/2:y=690,drawtext=fontfile='press-start.ttf':text='DANMAKU REBORN':fontcolor=0x8ff8e2:fontsize=40:x=(w-text_w)/2:y=830,drawtext=fontfile='press-start.ttf':text='PLAY THE DEMO':fontcolor=white:fontsize=40:x=(w-text_w)/2:y=1080","-c:v","libx264","-preset","veryfast","-crf","20","-pix_fmt","yuv420p",str(end)],check=True)
subprocess.run(["ffmpeg","-hide_banner","-loglevel","error","-y","-i",str(TMP/"gameplay.mp4"),"-i",str(end),"-filter_complex","[0:v][1:v]concat=n=2:v=1:a=0[v]","-map","[v]","-c:v","libx264","-preset","veryfast","-crf","20","-pix_fmt","yuv420p","-r","60",str(W/"CrownOfFeathers_Showcase_85s_DRAFT.mp4")],check=True)


