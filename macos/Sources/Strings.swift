import Foundation

enum Strings {
    private static let englishKey = "MiniFilip.UseEnglish"

    static var useEnglish: Bool {
        get {
            if UserDefaults.standard.object(forKey: englishKey) == nil {
                let preferred = Locale.preferredLanguages.first?.lowercased() ?? "en"
                return !preferred.hasPrefix("uk")
            }
            return UserDefaults.standard.bool(forKey: englishKey)
        }
        set { UserDefaults.standard.set(newValue, forKey: englishKey) }
    }

    static var optRefreshLocation: String {
        useEnglish ? "Refresh Location (IP)" : "Оновити місто (IP)"
    }

    static var optChooseCity: String {
        useEnglish ? "Choose City..." : "Обрати місто..."
    }

    static var cityPickerTitle: String {
        useEnglish ? "Weather City" : "Місто для погоди"
    }

    static var citySearchPlaceholder: String {
        useEnglish ? "Enter city name (e.g. Kyiv)" : "Введіть назву міста (напр. Київ)"
    }

    static var citySearchButton: String {
        useEnglish ? "Search" : "Знайти"
    }

    static var citySelectButton: String {
        useEnglish ? "Select City" : "Обрати місто"
    }

    static var cityAutoButton: String {
        useEnglish ? "Auto-Detect (IP)" : "Авто за IP"
    }

    static var cityAutoDetect: String {
        useEnglish ? "Auto-detect by IP" : "Автовизначення за IP"
    }

    static var cityModeManual: String { useEnglish ? "manual" : "вручну" }
    static var cityModeAuto: String { useEnglish ? "auto" : "авто" }

    static func formatCurrentCity(_ city: String, mode: String) -> String {
        useEnglish ? "City: \(city) (\(mode))" : "Місто: \(city) (\(mode))"
    }

    static var startupMoveWarningTitle: String {
        useEnglish ? "Move Mini Filip to Applications" : "Перемістіть Міні Філіпа в Applications"
    }

    static var startupMoveWarningBody: String {
        useEnglish
            ? "Please drag MiniFilip.app into the Applications folder before enabling Start with macOS."
            : "Будь ласка, спочатку перетягніть MiniFilip.app у папку Applications (Програми), а потім увімкніть автозапуск."
    }

    static var petName: String { useEnglish ? "Mini Filip" : "Міні Філіп" }

    static var menuQuietSleep: String {
        useEnglish ? "Do Not Disturb (Sleep in Bed)" : "Не заважати (спати в лежанці)"
    }

    static var menuWakeUp: String {
        useEnglish ? "Wake Up Mini Filip (Exit Quiet Mode)" : "Розбудити Міні Філіпа (вийти з тихого режиму)"
    }

    static var menuChaseCursor: String {
        useEnglish ? "Chase Cursor" : "Бігати за курсором"
    }

    static var menuBedToysFood: String {
        useEnglish ? "Bed, Toys & Food" : "Лежанка, іграшки та їжа"
    }

    static var menuOrangeBed: String {
        useEnglish ? "Orange Dog Bed" : "Помаранчева лежанка"
    }

    static var menuFoodBowl: String {
        useEnglish ? "Food Bowl" : "Миска з кормом"
    }

    static var menuWaterBowl: String {
        useEnglish ? "Water Bowl" : "Миска з водою"
    }

    static var menuRainUmbrella: String {
        useEnglish ? "Rain Umbrella" : "Парасолька від дощу"
    }

    static var menuSpawnBalloon: String {
        useEnglish ? "Spawn Balloon (Volleyball)" : "Запустити кульку (волейбол)"
    }

    static var menuTugOfWar: String {
        useEnglish ? "Tug-of-War Rope" : "Перетягування канату"
    }

    static var menuFeedNow: String {
        useEnglish ? "Feed Now" : "Погодувати зараз"
    }

    static var menuThrowBall: String {
        useEnglish ? "Throw Tennis Ball (Fetch)" : "Кинути тенісний м'ячик (апорт)"
    }

    static var menuThrowBone: String {
        useEnglish ? "Throw Pixel Bone (Fetch)" : "Кинути кісточку (апорт)"
    }

    static var menuSpawnButterfly: String {
        useEnglish ? "Spawn Butterfly" : "Запустити метелика"
    }

    static var menuSpawnFirefly: String {
        useEnglish ? "Spawn Firefly" : "Запустити світлячка"
    }

    static var menuLaserPointer: String {
        useEnglish ? "Laser Pointer (Esc to stop)" : "Лазерна указка (Esc — вимк.)"
    }

    static var menuClearToys: String {
        useEnglish ? "Clear All Toys" : "Прибрати всі іграшки"
    }

    static var menuTriggerAction: String {
        useEnglish ? "Trigger Action" : "Зробити дію"
    }

    static var actionWalk: String { useEnglish ? "Walk" : "Погуляти" }
    static var actionSit: String { useEnglish ? "Sit" : "Посидіти" }
    static var actionSleep: String { useEnglish ? "Sleep (In Bed)" : "Поспати (в лежанці)" }
    static var actionPlay: String { useEnglish ? "Play" : "Погратися" }
    static var actionStretch: String { useEnglish ? "Stretch" : "Потягнутися" }
    static var actionYawn: String { useEnglish ? "Yawn" : "Позіхнути" }
    static var actionEarScratch: String { useEnglish ? "Scratch Ear" : "Почухати вушко" }
    static var actionBellyRoll: String { useEnglish ? "Belly Roll" : "Показати животик" }
    static var actionJump: String { useEnglish ? "Jump" : "Стрибнути" }
    static var actionZoomies: String { useEnglish ? "Zoomies!" : "Зуміс (тигидик!)" }
    static var actionDig: String { useEnglish ? "Dig" : "Покопати" }
    static var actionDigThrough: String { useEnglish ? "Dig Through Screen" : "Прокопати екран" }
    static var actionSniff: String { useEnglish ? "Sniff" : "Понюхати" }
    static var actionPant: String { useEnglish ? "Pant (Hot Day)" : "Хекати (спека)" }
    static var actionDizzy: String { useEnglish ? "Dizzy" : "Запаморочення" }

    static var menuSize: String { useEnglish ? "Size" : "Розмір" }
    static var menuSettings: String { useEnglish ? "Settings" : "Налаштування" }

    static var optAutonomousLife: String {
        useEnglish ? "Autonomous Life (Toys, Food, Curiosity)" : "Самостійне життя (іграшки, їжа, цікавість)"
    }

    static var optHotDay: String {
        useEnglish ? "Hot Day Mode (Heat & Panting)" : "Режим спеки (втома та задишка)"
    }

    static var optAutoWeather: String {
        useEnglish ? "Auto Weather (Open-Meteo)" : "Авто-погода (Open-Meteo)"
    }

    static func formatAutoWeatherMenu(tempC: Double, isRaining: Bool, isSnowing: Bool) -> String {
        let rounded = Int(round(tempC))
        let tempStr = (rounded > 0 ? "+" : "") + "\(rounded)°C"
        if useEnglish {
            if isSnowing { return "Auto Weather: snow \(tempStr)" }
            return isRaining ? "Auto Weather: rain \(tempStr)" : "Auto Weather: \(tempStr)"
        }
        if isSnowing { return "Авто-погода: сніг \(tempStr)" }
        return isRaining ? "Авто-погода: дощ \(tempStr)" : "Авто-погода: \(tempStr)"
    }

    static var optThoughtBubbles: String {
        useEnglish ? "Thought Bubbles (Wants)" : "Хмарки думок (чого хоче)"
    }

    static var optPauseInCalls: String {
        useEnglish ? "Auto-Quiet During Calls" : "Тихий режим під час дзвінків"
    }

    static var menuPomodoro: String {
        useEnglish ? "Focus Mode (Pomodoro)" : "Фокус-режим (Помодоро)"
    }

    static var menuPomodoro25: String {
        useEnglish ? "25 min Work / 5 min Break" : "25 хв робота / 5 хв перерва"
    }

    static var menuPomodoro50: String {
        useEnglish ? "50 min Work / 10 min Break" : "50 хв робота / 10 хв перерва"
    }

    static var menuPomodoroAutoRepeat: String {
        useEnglish ? "Auto-Repeat Cycles" : "Автоповтор циклів"
    }

    static var menuPomodoroStop: String {
        useEnglish ? "Stop Focus" : "Зупинити фокус"
    }

    static var optStartup: String {
        useEnglish ? "Start with macOS" : "Запускати разом із macOS"
    }

    static var optLanguage: String {
        useEnglish ? "Мова: Українська" : "Language: English"
    }

    static var menuHowToPlay: String {
        useEnglish ? "How to Play with Mini Filip..." : "Як гратися з Міні Філіпом..."
    }

    static var menuExit: String { useEnglish ? "Quit" : "Вихід" }

    static var tagHungry: String { useEnglish ? "hungry" : "голодний" }
    static var tagPeckish: String { useEnglish ? "peckish" : "перекусив би" }
    static var tagFull: String { useEnglish ? "full" : "ситий" }

    static var tagSleepy: String { useEnglish ? "sleepy" : "сонний" }
    static var tagCalm: String { useEnglish ? "calm" : "спокійний" }
    static var tagEnergetic: String { useEnglish ? "energetic" : "бадьорий" }

    static var tagLonely: String { useEnglish ? "lonely" : "сумує" }
    static var tagContent: String { useEnglish ? "content" : "задоволений" }

    static var bondNew: String { useEnglish ? "getting to know you" : "знайомиться" }
    static var bondFriend: String { useEnglish ? "good friends" : "подружилися" }
    static var bondBest: String { useEnglish ? "best friends" : "найкращий друг" }

    static func formatMenuStatus(hunger: String, energy: String, social: String) -> String {
        "\(petName): \(hunger) • \(energy) • \(social)"
    }

    static func formatBondStatus(bondLabel: String) -> String {
        useEnglish ? "Bond: \(bondLabel)" : "Дружба: \(bondLabel)"
    }

    static var helpTitle: String {
        useEnglish ? "How to Play with Mini Filip" : "Як гратися з Міні Філіпом"
    }

    static var menuCheckUpdates: String { useEnglish ? "Check for Updates" : "Перевірити оновлення" }
    static var updateTitle: String { useEnglish ? "Mini Filip Updates" : "Оновлення Міні Філіпа" }
    static var updateCheckFailed: String {
        useEnglish ? "Could not check for updates right now." : "Не вдалося перевірити оновлення зараз."
    }
    static var updateDownloadButton: String { useEnglish ? "Download" : "Завантажити" }
    static var updateLaterButton: String { useEnglish ? "Later" : "Пізніше" }

    static func formatUpToDate(_ version: String) -> String {
        useEnglish ? "You already have the latest version (\(version))." : "У вас уже встановлена остання версія (\(version))."
    }

    static func formatUpdateAvailable(remote: String, local: String) -> String {
        useEnglish
            ? "A new version \(remote) is available (current: \(local)). Open the download page?"
            : "Доступна нова версія \(remote) (поточна: \(local)). Відкрити завантаження?"
    }

    static var helpBody: String {
        if useEnglish {
            return """
            • Click Filip to pet him and increase his happiness.
            • Double-click him to make him jump with joy.
            • Drag him anywhere on your screen (and shake gently to make him dizzy!).
            • Right-click Filip or use the menu bar icon to throw a ball/bone, spawn a butterfly or firefly, or turn on the laser pointer (press Esc to stop).
            • Enable Orange Bed, Food Bowl, and Water Bowl so he can eat, drink, and nap on his own.
            """
        } else {
            return """
            • Натисніть на Філіпа, щоб погладити його та підняти настрій.
            • Подвійний клік — радісний стрибок із сердечками.
            • Перетягніть його мишкою в будь-яке місце екрана (а якщо швидко потрусити — у нього запаморочиться голова!).
            • Правий клік по Філіпу або іконка у верхній панелі: кинути м'ячик чи кісточку, запустити метелика або увімкнути лазерну указку (Esc — вимкнути).
            • Увімкніть лежанку та миски з кормом і водою, щоб він сам їв, пив і відпочивав.
            """
        }
    }
}
