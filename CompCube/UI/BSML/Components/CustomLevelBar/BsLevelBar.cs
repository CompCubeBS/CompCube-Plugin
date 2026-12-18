using CompCube_Models.Models.Map;
using CompCube.Extensions;
using Reactive;
using Reactive.BeatSaber;
using Reactive.BeatSaber.Components;
using Reactive.Yoga;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CompCube.UI.BSML.Components.CustomLevelBar;

public class BsLevelBar : ReactiveComponent
{
    public CCBeatmapData? Data
    {
        get => _data.Value;
        set => _data.Value = value;
    }

    private State<CCBeatmapData?> _data = null!;

    private Image _image = null!;
    
    protected override GameObject Construct()
    {
        _data = Remember(null as CCBeatmapData);
        
        _data.AddCallback(UpdateLevelBarSprite);

        return new Background()
        {
            Sprite = BeatSaberResources.Sprites.background,
            Color = new Color(1f, 1f, 1f, 0f),
            PixelsPerUnit = 15f,
            
            FlexController =
            {
                FlexDirection = FlexDirection.Row,
                Gap = 3f,
                AlignItems = Align.FlexStart,
                AlignContent =  Align.FlexStart,
                JustifyContent = Justify.FlexStart,
            },
            
            FlexItem =
            {
                MinSize = new YogaVector(80f, 12.5f)
            },
            
            Children =
            {
                new Image()
                {
                    PreserveAspect = true,
                    FlexItem =
                    {
                        Size = new YogaVector(12.5f, 12.5f)
                    },
                    
                    Material = Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault(m => m.name == "UINoGlowRoundEdge"),
                }.Bind(ref _image), 
                
                new Layout()
                {
                    FlexController =
                    {
                        AlignItems = Align.FlexStart,
                        AlignContent =  Align.Center,
                        JustifyContent = Justify.FlexStart,
                        FlexDirection = FlexDirection.Column,
                    },
                    
                    Children =
                    {
                        new Label()
                        {
                            sText = _data.Map(x =>
                            {
                                if (x is null)
                                    return "yeah";
                                
                                return x.GetBeatmapLevel()!.songName;
                            }),
                            FontStyle = FontStyles.Italic,
                            Alignment = TextAlignmentOptions.MidlineLeft
                        },
                        new Label()
                        {
                            sText = _data.Map(x =>
                            {
                                if (x is null)
                                    return "goodness gracious!!! something has gone terribly wrong";
                                
                                var beatmap = x.GetBeatmapLevel()!;
                                
                                return beatmap.songAuthorName + $" [{string.Join(", ", beatmap.allMappers).FormatWithHtmlColor("#ff69b4")}]";
                            }),
                            FontStyle = FontStyles.Italic,
                            Alignment = TextAlignmentOptions.MidlineLeft,
                            Color = BeatSaberStyle.SecondaryTextColor
                        }
                    }
                }
            }
        }.Use();
    }

    private async void UpdateLevelBarSprite(CCBeatmapData? data)
    {
        try
        {
            if (data is not null)
            {
                _image.Sprite = await data.GetBeatmapLevel()?.previewMediaData.GetCoverSpriteAsync()!;
            }
        }
        catch (Exception e)
        {
            Plugin.Log.Error(e);
        }
    }
}