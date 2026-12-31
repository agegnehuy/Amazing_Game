from PIL import Image
fs="Assets/Art/UI/kidy_road_safety_logo.png|Assets/image/lg1(3).PNG|Assets/image/hh.png|Assets/Art/UI/SplashBackground.png|Assets/Art/UI/StageMap1.png|Assets/Art/Characters/PlayerBoy.png|Assets/Art/Characters/PlayerGirl.png|Assets/Resources/LevelPictures/Stage1.png|Assets/Art/UI/IconPlay.png".split("|")
o=Image.new("RGB",(1800,1350),"#888")
for i,f in enumerate(fs):
    m=Image.open(f).convert("RGBA");m.thumbnail((590,440));o.paste(m,(i%3*600+5,i//3*450+5),m)
o.save(".voyager/tmp/sheet.png")
