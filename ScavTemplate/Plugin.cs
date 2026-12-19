using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using MonoMod.RuntimeDetour;
using UnityEngine;
using Newtonsoft.Json.Linq;

using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

// Use the below namespaces if you want to use CUCoreLib features. You can remove them if you don't need them.
using CUCoreLib.ContentReload;
using CUCoreLib.Data;
using CUCoreLib.Helpers;
using CUCoreLib.Registries;
using CUCoreLib.Saving;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Drawing.Text;


namespace ModNamespace
{
    [BepInPlugin(ModGUID, ModName, ModVersion)]
    [BepInDependency("net.cucorelib", BepInDependency.DependencyFlags.HardDependency)] 
    public class Plugin : BaseUnityPlugin
    {
        public const string ModGUID = "com.Doppler.lanterns";
        public const string ModName = "Doppler's Expanded Lanterns";
        public const string ModVersion = "1.1.0";

        internal static new ManualLogSource Logger;
        private readonly Harmony _harmony = new(ModGUID);
        public static Plugin Instance { get; private set; } = null!;
        public void Awake()
        {
            Logger = base.Logger;
            Instance = this;

            _harmony.PatchAll();
            Logger.LogInfo($"Plugin {ModName} is loaded!");

            DoStuff();
        }

        private void DoStuff()
        {
            Sprite oilLanternSprite = AssetLoader.LoadEmbeddedSprite("OilLantern.png");
            Sprite oilLanternSpriteAlt = AssetLoader.LoadEmbeddedSprite("OilLanternAlt.png");

            Sprite electricLanternSprite = AssetLoader.LoadEmbeddedSprite("ElectricLantern.png");
            AudioClip electricLantern = AssetLoader.LoadEmbeddedAudio("ElectricLanternClick.mp3");

            ItemRegistry.Register(
                "oillantern",
                new CustomItemInfo
                {
                    fullName = "Hurricane Lantern",
                    description = "A heavy, old fashioned oil lantern that burns fuel to produce light. Heavy but burns for a long time.",
                    category = "utility",
                    weight = 1.8f,
                    value = 20,
                    usable = false,
                    usableOnLimb = false,
                    decayMinutes = 45f,
                    destroyAtZeroCondition = false,
                    rec = new Recognition(6),
                    tags = "belttool",
                    Light = new LightProperties(),

                }
                .AddSpawnComponent<LanternBehaviour>(),
                oilLanternSprite
                );

            ItemRegistry.Register(
                "electriclantern",
                new CustomItemInfo
                {
                    fullName = "Camping Lantern",
                    description = "A battery powered electrical lantern. Brightens the area it at the cost of battery. Use to turn on or off.",
                    category = "utility",
                    weight = 1.15f,
                    value = 25,
                    usable = true,
                    usableOnLimb = false,
                    decayMinutes = 60f,
                    decayInfo = 16, //battery decay
                    destroyAtZeroCondition = false,

                    Battery = new BatteryProperties
                    {
                        StartCharge = 1.0f,
                        SpawnWithBattery = true,
                        Preset = BatteryItem.BatteryPreset.Medium,
                    },

                    useAction = (body, item) =>
                    {
                        FlashlightBehaviour flashlightBehaviour = item.GetComponent<FlashlightBehaviour>();
                        flashlightBehaviour.state++;
                        if(flashlightBehaviour.state > 2) 
                        { 
                            flashlightBehaviour.state = 0; 
                        }

                        CUCoreUtils.playSoundAt(electricLantern, volume: 15.0f, delay: 0f, pitch: 0.5f, position: (Vector2)item.transform.position);
                    },
                    rec = new Recognition(7),
                    tags = "belttool",
                    Light = new LightProperties(),
                }
                .AddSpawnComponent<FlashlightBehaviour>(),
                electricLanternSprite
                );

            //constructing the lantern
            RecipeRegistry.Register(new Recipe
            {
                INT = 11,
                category = Recipes.RecipeCategory.Utilities,
                result = new RecipeResult { id = "oillantern", resultCondition = 0.0f },
                items = new List<RecipeItem>
                {
                    new RecipeItem(0f) { specificId = "scrappanel" },
                    new RecipeItem(0f) { specificId = "scrappanel" },
                    new RecipeItem(0f) { specificId = "scrappanel" },
                    new RecipeItem(0f) { specificId = "scraptube" },
                    new RecipeItem(0f) { specificId = "scraptube" },
                    new RecipeItem(0f) { specificId = "flexiglass" },
                    new RecipeItem(0f) { specificId = "flammablepowder" },
                    new RecipeItem(0f) { quality = "hammering", destroyItem = false},
                }
            });

            //refueling the lantern
            RecipeRegistry.Register(new Recipe
            {
                INT = 5,
                category = Recipes.RecipeCategory.Utilities,
                isRepair = true,
                result = new RecipeResult { id = "oillantern", resultCondition = 1.0f },
                items = new List<RecipeItem>
                {
                    new RecipeItem(0.0f) { specificId = "oillantern"},
                    new RecipeItem(250f) { specificId = "oil", isLiquid = true },
                }
            });
        }

        private sealed class LanternBehaviour : MonoBehaviour
        {
            private Item item;
            private SpriteRenderer spriteRenderer;

            Sprite oilLanternSprite = AssetLoader.LoadEmbeddedSprite("OilLantern.png");
            Sprite oilLanternSpriteAlt = AssetLoader.LoadEmbeddedSprite("OilLanternAlt.png");
            AudioClip oilLanternHiss = AssetLoader.LoadEmbeddedAudio("LanternClick.mp3");

            private void Awake()
            {
                item = GetComponent<Item>();
                spriteRenderer = item.GetComponent<SpriteRenderer>();

                CUCoreUtils.playSoundAt(oilLanternHiss, volume: 10.0f, delay: 0f, pitch: 0.5f, position: (Vector2)item.transform.position);
            }

            private void Update()
            {

                if (item.condition >= 0.1f)
                {
                    //Needs to be on update
                    //this creates the variable lighting effect of the lamp flickering
                    CUCoreUtils.SetItemLight(item, new LightProperties
                    {
                        //Apparently a 1.0, 1.0, 1.0 value so divide RGB by 255
                        Color = new Color(1f, 0.25f, 0f),
                        Intensity = (4f + ((Mathf.PerlinNoise1D(Time.time * 0.75f) - 0.5f) * 4.5f)) * Mathf.Clamp(item.condition, 0.25f, 1.0f),
                        PointLightOuterRadius = 37f,
                        PointLightInnerRadius = 2f,
                        PointLightOuterAngle = 360,
                        PointLightInnerAngle = 360,
                        FalloffIntensity = 0.75f,
                        AddLightItem = true,
                    });

                    spriteRenderer.sprite = oilLanternSprite;
                }
                else
                {
                    CUCoreUtils.SetItemLight(item, new LightProperties
                    {
                        //Apparently a 1.0, 1.0, 1.0 value so divide RGB by 255
                        Color = new Color(1f, 0.25f, 0f),
                        Intensity = 0f,
                        PointLightOuterRadius = 35f,
                        PointLightInnerRadius = 0.1f,
                        FalloffIntensity = 0.9f,
                        AddLightItem = true,
                    });

                    spriteRenderer.sprite = oilLanternSpriteAlt;
                }
            }
        }

        private sealed class FlashlightBehaviour : MonoBehaviour
        {
            private Item item;

            public int state;
            private float decayRate;

            private void Awake()
            {
                item = GetComponent<Item>();
            }

            private void Update()
            {
                if(!item.battery.hasCharge)
                {
                    state = 0;
                }

                switch (state)
                {
                    case 0:
                        decayRate = 0f;
                        item.nameAppend = Locale.GetOther("itemoff");

                        CUCoreUtils.SetItemLight(item, new LightProperties
                        {
                            Color = new Color(0.84f, 0.84f, 1f),
                            Intensity = 0f,
                            PointLightOuterRadius = 37f,
                            PointLightInnerRadius = 2f,
                            PointLightOuterAngle = 360,
                            PointLightInnerAngle = 360,
                            FalloffIntensity = 0.75f,
                            AddLightItem = true,
                        });

                        break;
                    case 1:
                        decayRate = 1f;
                        item.nameAppend = Locale.GetOther("itemhighlight");

                        CUCoreUtils.SetItemLight(item, new LightProperties
                        {
                            Color = new Color(0.84f, 0.84f, 1f),
                            Intensity = 2f,
                            PointLightOuterRadius = 37f,
                            PointLightInnerRadius = 2f,
                            PointLightOuterAngle = 360,
                            PointLightInnerAngle = 360,
                            FalloffIntensity = 0.75f,
                            AddLightItem = true,
                        });
                        break;
                    case 2:
                        decayRate = 0.45f;
                        item.nameAppend = Locale.GetOther("itemlowlight");

                        CUCoreUtils.SetItemLight(item, new LightProperties
                        {
                            Color = new Color(0.84f, 0.84f, 1f),
                            Intensity = 0.75f,
                            PointLightOuterRadius = 37f,
                            PointLightInnerRadius = 2f,
                            PointLightOuterAngle = 360,
                            PointLightInnerAngle = 360,
                            FalloffIntensity = 0.75f,
                            AddLightItem = true,
                        });
                        break;
                    default:
                        decayRate = 0f;
                        break;
                }
                item.decayMultiplier = decayRate;
            }
        }
    }
}
