CatFishSlap V2 UI sprites

All PNGs are RGBA. Borders are in Unity order (left, bottom, right, top),
measured in source pixels from the texture edges, including transparent padding.
Use a Full Rect sprite mesh for sliced images. A dash means no slicing.

File                    Size (px)     Border (px)
StatPanel.png           960 x 320     (52, 52, 52, 52)
PortraitFrame.png       256 x 256     -
HeartFull.png           128 x 128     -
HeartEmpty.png          128 x 128     -
ThresholdPanel.png      512 x 960     (58, 53, 58, 83)
GaugeTube.png           192 x 768     (53, 69, 53, 69)
NoticeBanner.png        1024 x 240    (107, 48, 107, 48)
NoticeSmall.png         640 x 144     (83, 39, 83, 39)
ActionButton.png        640 x 200     (39, 48, 39, 31)
DangerButton.png        640 x 200     (39, 48, 39, 31)
WoodButton.png          640 x 200     (39, 48, 39, 31)
DirectionTile.png       256 x 256     (46, 46, 46, 46)
SettingsGear.png        128 x 128     -
SettingsPanel.png       800 x 600     (62, 62, 62, 62)
SliderTrack.png         512 x 48      (26, 0, 26, 0)
SliderFill.png          512 x 48      (26, 0, 26, 0)
SliderKnob.png          96 x 96       -
CardRim.png             256 x 368     (36, 36, 36, 36)
README.txt              -             -

GaugeTube has four ticks at fifths of the source window. Vertical slicing
scales the ticks with the side rail. CardRim's 14 px neutral ring can be tinted.
