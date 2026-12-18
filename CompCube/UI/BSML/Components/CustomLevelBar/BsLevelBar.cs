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
            Color = new Color(1f, 1f, 1f, .05f),
            
            FlexController =
            {
                FlexDirection = FlexDirection.Row,
                Gap = 1f,
                JustifyContent = Justify.Center,
                AlignContent = Align.FlexStart
            },
            
            Children =
            {
                new Image()
                {
                    PreserveAspect = true,
                    FlexItem =
                    {
                        Size = new YogaVector(10, 10)
                    }
                }.Bind(ref _image), 
                
                new Layout()
                {
                    FlexController =
                    {
                        FlexDirection = FlexDirection.Column,
                        Gap = 1f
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
                            FontSize = 3,
                        },
                        new Label()
                        {
                            sText = _data.Map(x =>
                            {
                                if (x is null)
                                    return "goodness gracious!!! something has gone terribly wrong";
                                
                                var beatmap = x.GetBeatmapLevel()!;
                                
                                return beatmap.songAuthorName + $" [{string.Join(", ", beatmap.allMappers)}]";
                            }),
                            FontStyle = FontStyles.Italic,
                            FontSize = 2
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