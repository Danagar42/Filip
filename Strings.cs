using System;
using System.Globalization;

namespace FrenchiePet
{
    internal static class Strings
    {
        public static bool UseEnglish { get; set; }

        public static void ApplyLanguage(string languageSetting)
        {
            if (string.Equals(languageSetting, "en", StringComparison.OrdinalIgnoreCase))
            {
                UseEnglish = true;
            }
            else if (string.Equals(languageSetting, "uk", StringComparison.OrdinalIgnoreCase))
            {
                UseEnglish = false;
            }
            else
            {
                UseEnglish = !string.Equals(
                    CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
                    "uk",
                    StringComparison.OrdinalIgnoreCase);
            }
        }

        public static string PetName
        {
            get { return UseEnglish ? "Mini Filip" : "Міні Філіп"; }
        }

        public static string MissingSpriteSheet
        {
            get
            {
                return UseEnglish
                    ? "Could not find frenchie_sheet.png next to the executable or embedded in resources."
                    : "Не вдалося знайти frenchie_sheet.png поруч із програмою або у вбудованих ресурсах.";
            }
        }

        public static string MenuQuietSleep
        {
            get { return UseEnglish ? "Do Not Disturb (Sleep in Bed)" : "Не заважати (спати в лежанці)"; }
        }

        public static string MenuWakeUp
        {
            get { return UseEnglish ? "Wake Up Mini Filip (Exit Quiet Mode)" : "Розбудити Міні Філіпа (вийти з тихого режиму)"; }
        }

        public static string MenuChaseCursor
        {
            get { return UseEnglish ? "Chase Cursor" : "Бігати за курсором"; }
        }

        public static string MenuSitOnWindows
        {
            get { return UseEnglish ? "Sit on Windows" : "Сидіти на вікнах"; }
        }

        public static string MenuBedToysFood
        {
            get { return UseEnglish ? "Bed, Toys && Food" : "Лежанка, іграшки та їжа"; }
        }

        public static string MenuOrangeBed
        {
            get { return UseEnglish ? "Orange Dog Bed" : "Помаранчева лежанка"; }
        }

        public static string MenuFoodBowl
        {
            get { return UseEnglish ? "Food Bowl" : "Миска з кормом"; }
        }

        public static string MenuWaterBowl
        {
            get { return UseEnglish ? "Water Bowl" : "Миска з водою"; }
        }

        public static string MenuRainUmbrella
        {
            get { return UseEnglish ? "Rain Umbrella" : "Парасолька від дощу"; }
        }

        public static string MenuSpawnBalloon
        {
            get { return UseEnglish ? "Spawn Balloon (Volleyball)" : "Запустити кульку (волейбол)"; }
        }

        public static string MenuThrowBall
        {
            get { return UseEnglish ? "Throw Tennis Ball (Fetch)" : "Кинути тенісний м'ячик (апорт)"; }
        }

        public static string MenuThrowBone
        {
            get { return UseEnglish ? "Throw Pixel Bone (Fetch)" : "Кинути кісточку (апорт)"; }
        }

        public static string MenuSpawnButterfly
        {
            get { return UseEnglish ? "Spawn Butterfly" : "Запустити метелика"; }
        }

        public static string MenuSpawnFirefly
        {
            get { return UseEnglish ? "Spawn Firefly" : "Запустити світлячка"; }
        }

        public static string MenuLaserPointer
        {
            get { return UseEnglish ? "Laser Pointer (Ctrl+Alt+Esc)" : "Лазерна указка (Ctrl+Alt+Esc)"; }
        }

        public static string MenuTugOfWar
        {
            get { return UseEnglish ? "Tug-of-War Rope" : "Перетягування канату"; }
        }

        public static string MenuClearToys
        {
            get { return UseEnglish ? "Clear All Toys" : "Прибрати всі іграшки"; }
        }

        public static string MenuTriggerAction
        {
            get { return UseEnglish ? "Trigger Action" : "Зробити дію"; }
        }

        public static string ActionWalk { get { return UseEnglish ? "Walk" : "Погуляти"; } }
        public static string ActionSit { get { return UseEnglish ? "Sit" : "Посидіти"; } }
        public static string ActionSleep { get { return UseEnglish ? "Sleep (In Bed)" : "Поспати (в лежанці)"; } }
        public static string ActionPlay { get { return UseEnglish ? "Play" : "Погратися"; } }
        public static string ActionStretch { get { return UseEnglish ? "Stretch" : "Потягнутися"; } }
        public static string ActionYawn { get { return UseEnglish ? "Yawn" : "Позіхнути"; } }
        public static string ActionEarScratch { get { return UseEnglish ? "Scratch Ear" : "Почухати вушко"; } }
        public static string ActionBellyRoll { get { return UseEnglish ? "Belly Roll" : "Показати животик"; } }
        public static string ActionJump { get { return UseEnglish ? "Jump" : "Стрибнути"; } }
        public static string ActionZoomies { get { return UseEnglish ? "Zoomies!" : "Зуміс (тигидик!)"; } }
        public static string ActionPant { get { return UseEnglish ? "Pant (Hot Day)" : "Хекати (спека)"; } }
        public static string ActionDizzy { get { return UseEnglish ? "Dizzy" : "Запаморочення"; } }
        public static string ActionPeek { get { return UseEnglish ? "Peek from Screen Edge" : "Виглянути з краю екрана"; } }
        public static string ActionHideSeek { get { return UseEnglish ? "Hide && Seek (Behind Window)" : "Хованки (за вікном)"; } }
        public static string ActionDigThrough { get { return UseEnglish ? "Dig Through Screen" : "Прокопати екран"; } }

        public static string MenuSize { get { return UseEnglish ? "Size" : "Розмір"; } }
        public static string MenuSettings { get { return UseEnglish ? "Settings" : "Налаштування"; } }
        public static string OptAutonomousLife { get { return UseEnglish ? "Autonomous Life (Toys, Food, Curiosity)" : "Самостійне життя (іграшки, їжа, цікавість)"; } }
        public static string OptPeekOnMax { get { return UseEnglish ? "Peek on Maximized Windows" : "Виглядати на розгорнутих вікнах"; } }
        public static string OptHotDay { get { return UseEnglish ? "Hot Day Mode (Heat && Panting)" : "Режим спеки (втома та задишка)"; } }
        public static string OptAutoWeather { get { return UseEnglish ? "Auto Weather (Open-Meteo)" : "Авто-погода (Open-Meteo)"; } }
        public static string OptDesktopReactions { get { return UseEnglish ? "Desktop Reactions" : "Реакції на робочий стіл"; } }
        public static string OptBreakReminders { get { return UseEnglish ? "Break Reminders (Pomodoro && Late Night)" : "Турбота про перерви (90 хв і ніч)"; } }
        public static string OptThoughtBubbles { get { return UseEnglish ? "Thought Bubbles (Wants)" : "Хмарки думок (чого хоче)"; } }
        public static string OptFullscreenPause { get { return UseEnglish ? "Auto-Pause in Fullscreen" : "Пауза в повноекранному режимі"; } }
        public static string OptPauseInCalls { get { return UseEnglish ? "Auto-Quiet During Calls" : "Тихий режим під час дзвінків"; } }
        public static string OptAutoUpdate { get { return UseEnglish ? "Auto-Update on Startup" : "Авто-оновлення при старті"; } }
        public static string OptStartup { get { return UseEnglish ? "Start with Windows" : "Запускати разом із Windows"; } }
        public static string MenuCheckUpdates { get { return UseEnglish ? "Check for Updates..." : "Перевірити оновлення..."; } }
        public static string UpdateInstalling { get { return UseEnglish ? "New version found! Updating Mini Filip..." : "Знайдено нову версію! Оновлюю Міні Філіпа..."; } }
        public static string UpdateUpToDate { get { return UseEnglish ? "Mini Filip is already up to date." : "У вас уже найновіша версія Міні Філіпа."; } }
        public static string UpdateFailed { get { return UseEnglish ? "Could not check for updates right now." : "Не вдалося перевірити оновлення."; } }
        public static string MenuHowToPlay { get { return UseEnglish ? "How to Play with Mini Filip..." : "Як гратися з Міні Філіпом..."; } }
        public static string MenuExit { get { return UseEnglish ? "Exit" : "Вихід"; } }

        public static string MoodSleeping { get { return UseEnglish ? "sleeping" : "спить"; } }
        public static string MoodPanting { get { return UseEnglish ? "panting in heat" : "хекає від спеки"; } }
        public static string MoodDizzy { get { return UseEnglish ? "dizzy" : "запаморочився"; } }
        public static string MoodLaser { get { return UseEnglish ? "chasing laser" : "полює на лазер"; } }
        public static string MoodZoomies { get { return UseEnglish ? "zoomies!" : "гасає (зуміс!)"; } }
        public static string MoodButterfly { get { return UseEnglish ? "hunting butterfly" : "ловить метелика"; } }
        public static string MoodFirefly { get { return UseEnglish ? "watching fireflies" : "ловить світлячків"; } }
        public static string MoodRainShelter { get { return UseEnglish ? "hiding from rain" : "ховається від дощу"; } }
        public static string MoodDigging { get { return UseEnglish ? "digging" : "копає"; } }
        public static string MoodDrinking { get { return UseEnglish ? "drinking water" : "п'є воду"; } }
        public static string MoodCarryingTreasure { get { return UseEnglish ? "carrying a treasure" : "несе скарб"; } }
        public static string MoodSniffing { get { return UseEnglish ? "sniffing something new" : "обнюхує новинку"; } }
        public static string MoodTugOfWar { get { return UseEnglish ? "playing tug-of-war" : "тягне канат"; } }
        public static string MoodHideSeek { get { return UseEnglish ? "playing hide-and-seek" : "грає в хованки"; } }
        public static string MoodYawn { get { return UseEnglish ? "yawning" : "позіхає"; } }
        public static string MoodEarScratch { get { return UseEnglish ? "scratching ear" : "чухає вушко"; } }
        public static string MoodBellyRoll { get { return UseEnglish ? "rolling for belly rubs" : "просить почухати животик"; } }
        public static string MoodHungry { get { return UseEnglish ? "hungry" : "зголоднів"; } }
        public static string MoodTired { get { return UseEnglish ? "tired" : "втомився"; } }
        public static string MoodLonely { get { return UseEnglish ? "lonely" : "сумує"; } }
        public static string MoodLively { get { return UseEnglish ? "lively" : "бадьорий"; } }

        public static string TagHungry { get { return UseEnglish ? "hungry" : "голодний"; } }
        public static string TagFull { get { return UseEnglish ? "full" : "ситий"; } }
        public static string TagPeckish { get { return UseEnglish ? "peckish" : "перекусив би"; } }

        public static string TagSleepy { get { return UseEnglish ? "sleepy" : "сонний"; } }
        public static string TagEnergetic { get { return UseEnglish ? "energetic" : "бадьорий"; } }
        public static string TagCalm { get { return UseEnglish ? "calm" : "спокійний"; } }

        public static string TagLonely { get { return UseEnglish ? "lonely" : "сумує"; } }
        public static string TagContent { get { return UseEnglish ? "content" : "задоволений"; } }

        public static string BondNew { get { return UseEnglish ? "getting to know you" : "знайомиться"; } }
        public static string BondFriend { get { return UseEnglish ? "good friends" : "подружилися"; } }
        public static string BondBest { get { return UseEnglish ? "best friends" : "найкращий друг"; } }

        public static string FormatTrayMood(string moodWord)
        {
            return PetName + " — " + moodWord;
        }

        public static string FormatMenuStatus(string hungerTag, string energyTag, string socialTag)
        {
            return PetName + ": " + hungerTag + " • " + energyTag + " • " + socialTag;
        }

        public static string FormatAutoWeatherMenu(double tempC, bool isRaining)
        {
            return FormatAutoWeatherMenu(tempC, isRaining, false);
        }

        public static string FormatAutoWeatherMenu(double tempC, bool isRaining, bool isSnowing)
        {
            int rounded = (int)Math.Round(tempC);
            string tempStr = (rounded > 0 ? "+" : "") + rounded.ToString(System.Globalization.CultureInfo.InvariantCulture) + "°C";
            if (UseEnglish)
            {
                if (isSnowing) return string.Format("Auto Weather: snow {0}", tempStr);
                return isRaining
                    ? string.Format("Auto Weather: rain {0}", tempStr)
                    : string.Format("Auto Weather: {0}", tempStr);
            }
            if (isSnowing) return string.Format("Авто-погода: сніг {0}", tempStr);
            return isRaining
                ? string.Format("Авто-погода: дощ {0}", tempStr)
                : string.Format("Авто-погода: {0}", tempStr);
        }

        public static string FormatMenuStatusWithDays(int days, string hungerTag, string energyTag, string socialTag)
        {
            return UseEnglish
                ? string.Format("{0} (day {1}): {2} • {3} • {4}", PetName, days, hungerTag, energyTag, socialTag)
                : string.Format("{0} (разом {1} дн.): {2} • {3} • {4}", PetName, days, hungerTag, energyTag, socialTag);
        }

        public static string MenuFriendship { get { return UseEnglish ? "Our Friendship..." : "Наша дружба..."; } }
        public static string MenuPomodoro { get { return UseEnglish ? "Focus Mode (Pomodoro)" : "Фокус-режим (Помодоро)"; } }
        public static string MenuPomodoro25 { get { return UseEnglish ? "25 min Work / 5 min Break" : "25 хв робота / 5 хв перерва"; } }
        public static string MenuPomodoro50 { get { return UseEnglish ? "50 min Work / 10 min Break" : "50 хв робота / 10 хв перерва"; } }
        public static string MenuPomodoroStop { get { return UseEnglish ? "Stop Focus" : "Зупинити фокус"; } }
        public static string PomodoroPhaseWork { get { return UseEnglish ? "Focus" : "Фокус"; } }
        public static string PomodoroPhaseBreak { get { return UseEnglish ? "Break" : "Перерва"; } }
        public static string MenuHidePet { get { return UseEnglish ? "Hide Mini Filip" : "Сховати Філіпа"; } }
        public static string MenuHide30Min { get { return UseEnglish ? "For 30 min" : "На 30 хв"; } }
        public static string MenuHide1Hour { get { return UseEnglish ? "For 1 hour" : "На 1 год"; } }
        public static string MenuShowNow { get { return UseEnglish ? "Show Now" : "Показати зараз"; } }
        public static string MenuOpenSettings { get { return UseEnglish ? "Preferences..." : "Параметри..."; } }

        public static string FormatPomodoroCustom(int workMinutes, int breakMinutes)
        {
            return UseEnglish
                ? string.Format("{0} min Work / {1} min Break (Custom)", workMinutes, breakMinutes)
                : string.Format("{0} хв робота / {1} хв перерва (Свій)", workMinutes, breakMinutes);
        }

        public static string FormatPomodoroStarted(int workMinutes)
        {
            return UseEnglish
                ? string.Format("Focus mode: {0} min. Mini Filip will nap so he won't distract you.", workMinutes)
                : string.Format("Фокус-режим: {0} хв. Міні Філіп поспить, щоб не заважати.", workMinutes);
        }

        public static string FormatPomodoroWorkDone(int breakMinutes)
        {
            return UseEnglish
                ? string.Format("Focus session complete! Time for a {0} min break.", breakMinutes)
                : string.Format("Фокус-сесія завершена! Час перерви ({0} хв).", breakMinutes);
        }

        public static string FormatPomodoroRestarting(int workMinutes, int sessionNum)
        {
            return UseEnglish
                ? string.Format("Break finished! Starting focus session #{0} ({1} min).", sessionNum, workMinutes)
                : string.Format("Перерва закінчилась! Починаємо фокус-сесію #{0} ({1} хв).", sessionNum, workMinutes);
        }

        public static string PomodoroBreakDone
        {
            get
            {
                return UseEnglish
                    ? "Break finished! Ready for a new focus session."
                    : "Перерва закінчилась! Готовий до нової фокус-сесії.";
            }
        }

        public static string FormatUpdatedNotes(string notes)
        {
            return (UseEnglish ? "Updated: " : "Оновлено: ") + notes;
        }
    }
}
