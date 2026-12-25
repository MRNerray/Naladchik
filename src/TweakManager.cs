using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

namespace Naladchik
{
    public class TweakApplyResult
    {
        public bool Ok;
        public string Error = "";
    }

    public class TweakDef
    {
        public string Id = "";
        public string Category = "";
        public string Title = "";
        public string Description = "";
        public Func<bool> GetState;
        public Func<bool, TweakApplyResult> Apply;
    }

    public static class TweakManager
    {
        private const string GameBarPath = @"Software\Microsoft\GameBar";
        private const string GameDvrStorePath = @"System\GameConfigStore";
        private const string GameDvrPath = @"Software\Microsoft\Windows\CurrentVersion\GameDVR";
        private const string GraphicsPath = @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers";
        private const string DataCollectionPath = @"SOFTWARE\Policies\Microsoft\Windows\DataCollection";
        private const string AdvPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        private const string AdIdPath = @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo";
        private const string BgPath = @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications";
        private const string SearchPath = @"Software\Microsoft\Windows\CurrentVersion\Search";
        private const string DeskPath = @"Control Panel\Desktop";
        private const string MousePath = @"Control Panel\Mouse";
        private const string ClassicMenuParent = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
        private const string ClassicMenuKey = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32";
        private const string MouseBackupPath = @"Software\Naladchik\MouseBackup";
        private const string PriorityPath = @"SYSTEM\CurrentControlSet\Control\PriorityControl";
        private const string PriorityBackupPath = @"Software\Naladchik\PriorityBackup";
        private const string PowerThrottlingPath = @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling";
        private const string PersonalizePath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        private const string ContentDeliveryPath = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
        private const string AutoplayPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers";
        private const string PowerSessionPath = @"SYSTEM\CurrentControlSet\Control\Session Manager\Power";
        private const string PowerControlPath = @"SYSTEM\CurrentControlSet\Control\Power";
        private const string SysMainServicePath = @"SYSTEM\CurrentControlSet\Services\SysMain";

        private static void BroadcastSettingChange(string area)
        {
            try
            {
                UIntPtr result;
                Native.SendMessageTimeout(new IntPtr(0xFFFF), 0x001A, UIntPtr.Zero, area, 2, 1000, out result);
            }
            catch { }
        }

        private static int? ReadDword(RegistryKey root, string path, string name)
        {
            try
            {
                using (RegistryKey k = root.OpenSubKey(path, false))
                {
                    if (k == null) return null;
                    object v = k.GetValue(name);
                    if (v == null) return null;
                    return Convert.ToInt32(v);
                }
            }
            catch { return null; }
        }

        private static string ReadStr(RegistryKey root, string path, string name, string def)
        {
            try
            {
                using (RegistryKey k = root.OpenSubKey(path, false))
                {
                    if (k == null) return def;
                    object v = k.GetValue(name);
                    return v == null ? def : Convert.ToString(v);
                }
            }
            catch { return def; }
        }

        private static void WriteDword(RegistryKey root, string path, string name, int value)
        {
            using (RegistryKey k = root.CreateSubKey(path))
            {
                k.SetValue(name, value, RegistryValueKind.DWord);
            }
        }

        private static void WriteStr(RegistryKey root, string path, string name, string value)
        {
            using (RegistryKey k = root.CreateSubKey(path))
            {
                k.SetValue(name, value, RegistryValueKind.String);
            }
        }

        private static void DeleteValue(RegistryKey root, string path, string name)
        {
            try
            {
                using (RegistryKey k = root.OpenSubKey(path, true))
                {
                    if (k != null) k.DeleteValue(name, false);
                }
            }
            catch { }
        }

        private static TweakApplyResult Ok()
        {
            TweakApplyResult r = new TweakApplyResult();
            r.Ok = true;
            return r;
        }

        private static TweakApplyResult Fail(string msg)
        {
            TweakApplyResult r = new TweakApplyResult();
            r.Ok = false;
            r.Error = msg;
            return r;
        }

        private static TweakApplyResult Guard(Action a)
        {
            try
            {
                a();
                return Ok();
            }
            catch (UnauthorizedAccessException)
            {
                return Fail("Недостаточно прав. Запустите «Наладчик» от имени администратора (Настройки → Перезапустить от имени администратора).");
            }
            catch (System.Security.SecurityException)
            {
                return Fail("Недостаточно прав. Запустите «Наладчик» от имени администратора (Настройки → Перезапустить от имени администратора).");
            }
            catch (Exception ex)
            {
                return Fail("Не удалось применить изменение: " + ex.Message);
            }
        }

        private static int ParseInt(string s, int def)
        {
            int v;
            if (int.TryParse(s, out v)) return v;
            return def;
        }

        public static List<TweakDef> GetTweaks()
        {
            List<TweakDef> list = new List<TweakDef>();

            list.Add(new TweakDef
            {
                Id = "gamemode", Category = "Игры", Title = "Игровой режим Windows",
                Description = "Приоритет игр и меньше фоновой активности во время игры. Применяется сразу.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.CurrentUser, GameBarPath, "AutoGameModeEnabled");
                    return !v.HasValue || v.Value != 0;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate { WriteDword(Registry.CurrentUser, GameBarPath, "AutoGameModeEnabled", on ? 1 : 0); });
                }
            });

            list.Add(new TweakDef
            {
                Id = "gamedvr", Category = "Игры", Title = "Отключить фоновую запись (Game DVR)",
                Description = "Отключает фоновую запись клипов через Game Bar и освобождает ресурсы.",
                GetState = delegate
                {
                    int? a = ReadDword(Registry.CurrentUser, GameDvrStorePath, "GameDVR_Enabled");
                    int? b = ReadDword(Registry.CurrentUser, GameDvrPath, "AppCaptureEnabled");
                    int? c = ReadDword(Registry.CurrentUser, GameDvrPath, "HistoricalCaptureEnabled");
                    return a.HasValue && a.Value == 0 && b.HasValue && b.Value == 0 && c.HasValue && c.Value == 0;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate
                    {
                        WriteDword(Registry.CurrentUser, GameDvrStorePath, "GameDVR_Enabled", on ? 0 : 1);
                        WriteDword(Registry.CurrentUser, GameDvrPath, "AppCaptureEnabled", on ? 0 : 1);
                        WriteDword(Registry.CurrentUser, GameDvrPath, "HistoricalCaptureEnabled", on ? 0 : 1);
                    });
                }
            });

            list.Add(new TweakDef
            {
                Id = "hags", Category = "Игры", Title = "Аппаратное планирование GPU (HAGS)",
                Description = "Планирование графических задач силами GPU. Нужны права администратора и перезагрузка.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.LocalMachine, GraphicsPath, "HwSchMode");
                    return v.HasValue && v.Value == 2;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate { WriteDword(Registry.LocalMachine, GraphicsPath, "HwSchMode", on ? 2 : 1); });
                }
            });

            list.Add(new TweakDef
            {
                Id = "powerthrottling", Category = "Игры", Title = "Отключить энергосбережение фоновых задач",
                Description = "Запрещает Windows замедлять фоновые процессы (Power Throttling). Нужны права администратора.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.LocalMachine, PowerThrottlingPath, "PowerThrottlingOff");
                    return v.HasValue && v.Value == 1;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate
                    {
                        if (on) WriteDword(Registry.LocalMachine, PowerThrottlingPath, "PowerThrottlingOff", 1);
                        else DeleteValue(Registry.LocalMachine, PowerThrottlingPath, "PowerThrottlingOff");
                    });
                }
            });

            list.Add(new TweakDef
            {
                Id = "priority", Category = "Игры", Title = "Игровой приоритет (квант времени)",
                Description = "Увеличивает квант времени активной игры (Win32PrioritySeparation = 38). Нужны права администратора.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.LocalMachine, PriorityPath, "Win32PrioritySeparation");
                    return v.HasValue && v.Value == 38;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate
                    {
                        if (on)
                        {
                            if (ReadDword(Registry.CurrentUser, PriorityBackupPath, "Had") == null)
                            {
                                int? raw = ReadDword(Registry.LocalMachine, PriorityPath, "Win32PrioritySeparation");
                                WriteDword(Registry.CurrentUser, PriorityBackupPath, "Had", raw.HasValue ? 1 : 0);
                                WriteDword(Registry.CurrentUser, PriorityBackupPath, "Raw", raw.HasValue ? raw.Value : 2);
                            }
                            WriteDword(Registry.LocalMachine, PriorityPath, "Win32PrioritySeparation", 38);
                        }
                        else
                        {
                            int? had = ReadDword(Registry.CurrentUser, PriorityBackupPath, "Had");
                            int? raw = ReadDword(Registry.CurrentUser, PriorityBackupPath, "Raw");
                            if (had.HasValue && had.Value == 1)
                                WriteDword(Registry.LocalMachine, PriorityPath, "Win32PrioritySeparation", raw.HasValue ? raw.Value : 2);
                            else
                                DeleteValue(Registry.LocalMachine, PriorityPath, "Win32PrioritySeparation");
                            try { Registry.CurrentUser.DeleteSubKeyTree(PriorityBackupPath, false); } catch { }
                        }
                    });
                }
            });

            list.Add(new TweakDef
            {
                Id = "animations", Category = "Интерфейс", Title = "Анимации окон",
                Description = "Плавное открытие и сворачивание окон. Выключение ускоряет интерфейс.",
                GetState = delegate
                {
                    try
                    {
                        int v = 0;
                        if (Native.SystemParametersInfoRef(Native.SPI_GETCLIENTAREAANIMATION, 0, ref v, 0)) return v != 0;
                    }
                    catch { }
                    return true;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate
                    {
                        bool ok = Native.SystemParametersInfoSet(Native.SPI_SETCLIENTAREAANIMATION, on ? 1u : 0u, IntPtr.Zero,
                            Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE);
                        if (!ok) throw new InvalidOperationException("Windows отклонила изменение параметра анимаций.");
                    });
                }
            });

            list.Add(new TweakDef
            {
                Id = "classicmenu", Category = "Интерфейс", Title = "Классическое контекстное меню",
                Description = "Меню правой кнопки в стиле Windows 10. Перезапустите Проводник в «Утилитах».",
                GetState = delegate
                {
                    try
                    {
                        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(ClassicMenuKey, false))
                            return k != null;
                    }
                    catch { return false; }
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate
                    {
                        if (on)
                        {
                            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(ClassicMenuKey))
                                k.SetValue("", "", RegistryValueKind.String);
                        }
                        else
                        {
                            Registry.CurrentUser.DeleteSubKeyTree(ClassicMenuParent, false);
                        }
                    });
                }
            });

            list.Add(new TweakDef
            {
                Id = "menudelay", Category = "Интерфейс", Title = "Быстрое контекстное меню",
                Description = "Убирает задержку появления меню правой кнопки мыши (20 мс вместо 400 мс).",
                GetState = delegate { return ReadStr(Registry.CurrentUser, DeskPath, "MenuShowDelay", "400") == "20"; },
                Apply = delegate(bool on)
                {
                    return Guard(delegate { WriteStr(Registry.CurrentUser, DeskPath, "MenuShowDelay", on ? "20" : "400"); });
                }
            });

            list.Add(new TweakDef
            {
                Id = "fileext", Category = "Интерфейс", Title = "Показывать расширения файлов",
                Description = "Показывает расширения (.exe, .txt и др.) в Проводнике.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.CurrentUser, AdvPath, "HideFileExt");
                    return v.HasValue && v.Value == 0;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate
                    {
                        WriteDword(Registry.CurrentUser, AdvPath, "HideFileExt", on ? 0 : 1);
                        try { Native.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); } catch { }
                    });
                }
            });

            list.Add(new TweakDef
            {
                Id = "mouseaccel", Category = "Интерфейс", Title = "Отключить ускорение мыши",
                Description = "Ровное движение указателя. Исходные настройки сохраняются и возвращаются при выключении.",
                GetState = delegate
                {
                    string s = ReadStr(Registry.CurrentUser, MousePath, "MouseSpeed", "1");
                    string t1 = ReadStr(Registry.CurrentUser, MousePath, "MouseThreshold1", "6");
                    string t2 = ReadStr(Registry.CurrentUser, MousePath, "MouseThreshold2", "10");
                    return s == "0" && t1 == "0" && t2 == "0";
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate
                    {
                        if (on)
                        {
                            if (ReadStr(Registry.CurrentUser, MouseBackupPath, "Speed", null) == null)
                            {
                                WriteStr(Registry.CurrentUser, MouseBackupPath, "Speed", ReadStr(Registry.CurrentUser, MousePath, "MouseSpeed", "1"));
                                WriteStr(Registry.CurrentUser, MouseBackupPath, "Thr1", ReadStr(Registry.CurrentUser, MousePath, "MouseThreshold1", "6"));
                                WriteStr(Registry.CurrentUser, MouseBackupPath, "Thr2", ReadStr(Registry.CurrentUser, MousePath, "MouseThreshold2", "10"));
                            }
                            WriteStr(Registry.CurrentUser, MousePath, "MouseSpeed", "0");
                            WriteStr(Registry.CurrentUser, MousePath, "MouseThreshold1", "0");
                            WriteStr(Registry.CurrentUser, MousePath, "MouseThreshold2", "0");
                            if (!Native.SystemParametersInfoArr(Native.SPI_SETMOUSE, 0, new int[] { 0, 0, 0 },
                                Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE))
                                throw new InvalidOperationException("Windows отклонила изменение параметров мыши.");
                        }
                        else
                        {
                            string speed = ReadStr(Registry.CurrentUser, MouseBackupPath, "Speed", "1");
                            string t1 = ReadStr(Registry.CurrentUser, MouseBackupPath, "Thr1", "6");
                            string t2 = ReadStr(Registry.CurrentUser, MouseBackupPath, "Thr2", "10");
                            WriteStr(Registry.CurrentUser, MousePath, "MouseSpeed", speed);
                            WriteStr(Registry.CurrentUser, MousePath, "MouseThreshold1", t1);
                            WriteStr(Registry.CurrentUser, MousePath, "MouseThreshold2", t2);
                            if (!Native.SystemParametersInfoArr(Native.SPI_SETMOUSE, 0,
                                new int[] { ParseInt(t1, 6), ParseInt(t2, 10), ParseInt(speed, 1) },
                                Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE))
                                throw new InvalidOperationException("Windows отклонила изменение параметров мыши.");
                            try { Registry.CurrentUser.DeleteSubKeyTree(MouseBackupPath, false); } catch { }
                        }
                    });
                }
            });

            list.Add(new TweakDef
            {
                Id = "transparency", Category = "Интерфейс", Title = "Прозрачность окон",
                Description = "Эффекты прозрачности и размытия Windows. Выключение ускоряет интерфейс.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.CurrentUser, PersonalizePath, "EnableTransparency");
                    return !v.HasValue || v.Value != 0;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate
                    {
                        WriteDword(Registry.CurrentUser, PersonalizePath, "EnableTransparency", on ? 1 : 0);
                        BroadcastSettingChange("ImmersiveColorSet");
                    });
                }
            });

            list.Add(new TweakDef
            {
                Id = "widgets", Category = "Интерфейс", Title = "Скрыть виджеты на панели задач",
                Description = "Убирает кнопку виджетов с панели задач. Если не применилось сразу — перезапустите Проводник.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.CurrentUser, AdvPath, "TaskbarDa");
                    return v.HasValue && v.Value == 0;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate { WriteDword(Registry.CurrentUser, AdvPath, "TaskbarDa", on ? 0 : 1); });
                }
            });

            list.Add(new TweakDef
            {
                Id = "taskbarleft", Category = "Интерфейс", Title = "Панель задач слева",
                Description = "Выравнивает «Пуск» и приложения по левому краю. Нужен перезапуск Проводника.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.CurrentUser, AdvPath, "TaskbarAl");
                    return v.HasValue && v.Value == 0;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate { WriteDword(Registry.CurrentUser, AdvPath, "TaskbarAl", on ? 0 : 1); });
                }
            });

            list.Add(new TweakDef
            {
                Id = "seconds", Category = "Интерфейс", Title = "Секунды в часах",
                Description = "Показывает секунды в системных часах. Нужен перезапуск Проводника.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.CurrentUser, AdvPath, "ShowSecondsInSystemClock");
                    return v.HasValue && v.Value == 1;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate { WriteDword(Registry.CurrentUser, AdvPath, "ShowSecondsInSystemClock", on ? 1 : 0); });
                }
            });

            list.Add(new TweakDef
            {
                Id = "hiddenfiles", Category = "Интерфейс", Title = "Показывать скрытые файлы",
                Description = "Отображает скрытые файлы и папки в Проводнике.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.CurrentUser, AdvPath, "Hidden");
                    return v.HasValue && v.Value == 1;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate { WriteDword(Registry.CurrentUser, AdvPath, "Hidden", on ? 1 : 2); });
                }
            });

            list.Add(new TweakDef
            {
                Id = "checkboxes", Category = "Интерфейс", Title = "Галочки для выбора файлов",
                Description = "Включает флажки в Проводнике для выбора нескольких файлов.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.CurrentUser, AdvPath, "AutoCheckSelect");
                    return v.HasValue && v.Value == 1;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate { WriteDword(Registry.CurrentUser, AdvPath, "AutoCheckSelect", on ? 1 : 0); });
                }
            });

            list.Add(new TweakDef
            {
                Id = "launchto", Category = "Интерфейс", Title = "Проводник открывает «Этот компьютер»",
                Description = "Вместо «Главной» Проводник запускается с раздела «Этот компьютер».",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.CurrentUser, AdvPath, "LaunchTo");
                    return v.HasValue && v.Value == 1;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate { WriteDword(Registry.CurrentUser, AdvPath, "LaunchTo", on ? 1 : 2); });
                }
            });

            list.Add(new TweakDef
            {
                Id = "quickaccess", Category = "Интерфейс", Title = "Без недавних файлов в Проводнике",
                Description = "Скрывает списки «Недавние» и «Частые» в Проводнике.",
                GetState = delegate
                {
                    int? a = ReadDword(Registry.CurrentUser, AdvPath, "ShowRecent");
                    int? b = ReadDword(Registry.CurrentUser, AdvPath, "ShowFrequent");
                    return a.HasValue && a.Value == 0 && b.HasValue && b.Value == 0;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate
                    {
                        WriteDword(Registry.CurrentUser, AdvPath, "ShowRecent", on ? 0 : 1);
                        WriteDword(Registry.CurrentUser, AdvPath, "ShowFrequent", on ? 0 : 1);
                    });
                }
            });

            list.Add(new TweakDef
            {
                Id = "darktheme", Category = "Интерфейс", Title = "Тёмная тема Windows",
                Description = "Тёмное оформление системы и приложений. Если не применилось сразу — перезапустите Проводник.",
                GetState = delegate
                {
                    int? a = ReadDword(Registry.CurrentUser, PersonalizePath, "AppsUseLightTheme");
                    int? b = ReadDword(Registry.CurrentUser, PersonalizePath, "SystemUsesLightTheme");
                    return a.HasValue && a.Value == 0 && b.HasValue && b.Value == 0;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate
                    {
                        WriteDword(Registry.CurrentUser, PersonalizePath, "AppsUseLightTheme", on ? 0 : 1);
                        WriteDword(Registry.CurrentUser, PersonalizePath, "SystemUsesLightTheme", on ? 0 : 1);
                        BroadcastSettingChange("ImmersiveColorSet");
                    });
                }
            });

            list.Add(new TweakDef
            {
                Id = "sysmain", Category = "Система", Title = "Отключить службу SysMain (Superfetch)",
                Description = "Снижает фоновую нагрузку на диск и память. Нужны права администратора.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.LocalMachine, SysMainServicePath, "Start");
                    return v.HasValue && v.Value == 4;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate
                    {
                        WriteDword(Registry.LocalMachine, SysMainServicePath, "Start", on ? 4 : 2);
                        int code;
                        ProcessRunner.Run("sc.exe", on ? "stop SysMain" : "start SysMain", 6000, out code);
                    });
                }
            });

            list.Add(new TweakDef
            {
                Id = "autoplay", Category = "Система", Title = "Отключить автовоспроизведение",
                Description = "Запрещает автоматический запуск файлов и программ с подключённых носителей.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.CurrentUser, AutoplayPath, "DisableAutoplay");
                    return v.HasValue && v.Value == 1;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate { WriteDword(Registry.CurrentUser, AutoplayPath, "DisableAutoplay", on ? 1 : 0); });
                }
            });

            list.Add(new TweakDef
            {
                Id = "faststartup", Category = "Система", Title = "Быстрый запуск Windows",
                Description = "Гибридный быстрый запуск Windows. Отключение полезно при проблемах с драйверами. Нужны права администратора.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.LocalMachine, PowerSessionPath, "HiberbootEnabled");
                    return !v.HasValue || v.Value != 0;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate { WriteDword(Registry.LocalMachine, PowerSessionPath, "HiberbootEnabled", on ? 1 : 0); });
                }
            });

            list.Add(new TweakDef
            {
                Id = "hibernation", Category = "Система", Title = "Гибернация",
                Description = "Отключает гибернацию и освобождает hiberfil.sys. Нужны права администратора.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.LocalMachine, PowerControlPath, "HibernateEnabled");
                    if (v.HasValue) return v.Value != 0;
                    try
                    {
                        string root = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
                        return File.Exists(Path.Combine(root, "hiberfil.sys"));
                    }
                    catch { return false; }
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate
                    {
                        int code;
                        ProcessRunner.Run("powercfg.exe", "/h " + (on ? "on" : "off"), 8000, out code);
                        if (code != 0)
                            throw new InvalidOperationException("powercfg не смог изменить режим гибернации. Проверьте права администратора.");
                    });
                }
            });

            list.Add(new TweakDef
            {
                Id = "starttrack", Category = "Система", Title = "Без истории в меню «Пуск»",
                Description = "Убирает недавние документы и часто используемые приложения из меню «Пуск».",
                GetState = delegate
                {
                    int? a = ReadDword(Registry.CurrentUser, AdvPath, "Start_TrackDocs");
                    int? b = ReadDword(Registry.CurrentUser, AdvPath, "Start_TrackProgs");
                    return a.HasValue && a.Value == 0 && b.HasValue && b.Value == 0;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate
                    {
                        WriteDword(Registry.CurrentUser, AdvPath, "Start_TrackDocs", on ? 0 : 1);
                        WriteDword(Registry.CurrentUser, AdvPath, "Start_TrackProgs", on ? 0 : 1);
                    });
                }
            });

            list.Add(new TweakDef
            {
                Id = "telemetry", Category = "Конфиденциальность", Title = "Отключить телеметрию",
                Description = "Запрещает отправку диагностических данных. Нужны права администратора.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.LocalMachine, DataCollectionPath, "AllowTelemetry");
                    return v.HasValue && v.Value == 0;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate
                    {
                        if (on) WriteDword(Registry.LocalMachine, DataCollectionPath, "AllowTelemetry", 0);
                        else DeleteValue(Registry.LocalMachine, DataCollectionPath, "AllowTelemetry");
                    });
                }
            });

            list.Add(new TweakDef
            {
                Id = "adid", Category = "Конфиденциальность", Title = "Отключить рекламный идентификатор",
                Description = "Запрещает приложениям использовать идентификатор для персонализированной рекламы.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.CurrentUser, AdIdPath, "Enabled");
                    return v.HasValue && v.Value == 0;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate { WriteDword(Registry.CurrentUser, AdIdPath, "Enabled", on ? 0 : 1); });
                }
            });

            list.Add(new TweakDef
            {
                Id = "bgapps", Category = "Конфиденциальность", Title = "Отключить фоновые приложения",
                Description = "Запрещает магазинным приложениям работать в фоне и расходовать ресурсы.",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.CurrentUser, BgPath, "GlobalUserDisabled");
                    return v.HasValue && v.Value == 1;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate { WriteDword(Registry.CurrentUser, BgPath, "GlobalUserDisabled", on ? 1 : 0); });
                }
            });

            list.Add(new TweakDef
            {
                Id = "bing", Category = "Конфиденциальность", Title = "Отключить Bing в поиске",
                Description = "Убирает веб-результаты Bing из поиска «Пуск» (на части сборок Windows 11 может не действовать).",
                GetState = delegate
                {
                    int? v = ReadDword(Registry.CurrentUser, SearchPath, "BingSearchEnabled");
                    return v.HasValue && v.Value == 0;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate { WriteDword(Registry.CurrentUser, SearchPath, "BingSearchEnabled", on ? 0 : 1); });
                }
            });

            list.Add(new TweakDef
            {
                Id = "suggestions", Category = "Конфиденциальность", Title = "Отключить советы и предложения",
                Description = "Убирает подсказки и рекомендации Windows в параметрах и меню «Пуск».",
                GetState = delegate
                {
                    int? a = ReadDword(Registry.CurrentUser, ContentDeliveryPath, "SoftLandingEnabled");
                    int? b = ReadDword(Registry.CurrentUser, ContentDeliveryPath, "SubscribedContent-338389Enabled");
                    return a.HasValue && a.Value == 0 && b.HasValue && b.Value == 0;
                },
                Apply = delegate(bool on)
                {
                    return Guard(delegate
                    {
                        WriteDword(Registry.CurrentUser, ContentDeliveryPath, "SoftLandingEnabled", on ? 0 : 1);
                        WriteDword(Registry.CurrentUser, ContentDeliveryPath, "SubscribedContent-338389Enabled", on ? 0 : 1);
                    });
                }
            });

            return list;
        }
    }
}
