namespace RideVasil.Services.Localization
{
    // Macedonian versions of the texts the backend sends to users. The key is the English text exactly
    // as the code writes it, with {0}, {1}... where the code fills something in. A text that is missing
    // here is shown in English; TranslationCoverageTests fails when a service throws one that isn't listed.
    // The texts of the pages themselves are in Frontend/src/i18n/mk.json.
    public static class MacedonianTexts
    {
        // the names in the database (SeedData) -> Macedonian
        public static readonly IReadOnlyDictionary<string, string> Cities = new Dictionary<string, string>
        {
            ["Skopje"] = "Скопје",
            ["Bitola"] = "Битола",
            ["Ohrid"] = "Охрид",
            ["Strumica"] = "Струмица",
            ["Tetovo"] = "Тетово",
            ["Kumanovo"] = "Куманово",
            ["Prilep"] = "Прилеп",
            ["Štip"] = "Штип",
            ["Veles"] = "Велес",
            ["Gostivar"] = "Гостивар",
            ["Struga"] = "Струга",
            ["Kičevo"] = "Кичево",
            ["Kavadarci"] = "Кавадарци",
            ["Negotino"] = "Неготино",
            ["Kočani"] = "Кочани",
            ["Radoviš"] = "Радовиш",
            ["Gevgelija"] = "Гевгелија",
            ["Debar"] = "Дебар",
            ["Kriva Palanka"] = "Крива Паланка",
            ["Delčevo"] = "Делчево",
            ["Berovo"] = "Берово",
            ["Vinica"] = "Виница",
            ["Sveti Nikole"] = "Свети Николе",
            ["Probištip"] = "Пробиштип",
            ["Kratovo"] = "Кратово",
            ["Krusevo"] = "Крушево",
            ["Resen"] = "Ресен",
            ["Bogdanci"] = "Богданци",
            ["Valandovo"] = "Валандово",
            ["Demir Kapija"] = "Демир Капија",
            ["Demir Hisar"] = "Демир Хисар",
            ["Makedonski Brod"] = "Македонски Брод",
            ["Pehčevo"] = "Пехчево",
            ["Rosoman"] = "Росоман"
        };

        // field names that get filled into messages like "{0} is required"
        public static readonly IReadOnlyDictionary<string, string> Fields = new Dictionary<string, string>
        {
            ["First name"] = "Име",
            ["Last name"] = "Презиме",
            ["Passenger first name"] = "Име на патник",
            ["Passenger last name"] = "Презиме на патник",
            ["Name"] = "Име",
            ["Email"] = "Е-пошта",
            ["Password"] = "Лозинка",
            ["Current password"] = "Тековна лозинка",
            ["New password"] = "Нова лозинка",
            ["Phone"] = "Телефон",
            ["Gender"] = "Пол",
            ["Date of birth"] = "Датум на раѓање",
            ["Departure time"] = "Време на поаѓање",
            ["Departure date"] = "Датум на поаѓање",
            ["Available seats"] = "Слободни места",
            ["Price per seat"] = "Цена по место",
            ["Car make"] = "Марка",
            ["Car model"] = "Модел",
            ["Car year"] = "Година на автомобилот",
            ["Car color"] = "Боја",
            ["License plate"] = "Регистарска табличка",
            ["Make"] = "Марка",
            ["Model"] = "Модел",
            ["Year"] = "Година",
            ["Color"] = "Боја",
            ["Notes"] = "Забелешки",
            ["Comment"] = "Коментар",
            ["Message"] = "Порака",
            ["Text"] = "Текст",
            ["Score"] = "Оценка",
            ["Date"] = "Датум"
        };

        // errors and confirmations
        public static readonly IReadOnlyDictionary<string, string> Messages = new Dictionary<string, string>
        {
            // general
            ["Unexpected error"] = "Настана неочекувана грешка",
            ["Too many login attempts. Please wait a minute and try again."] = "Премногу обиди за најава. Почекајте една минута и обидете се повторно.",
            ["Too many requests. Please wait a minute and try again."] = "Премногу барања. Почекајте една минута и обидете се повторно.",
            ["Request body is required"] = "Недостасуваат податоци во барањето",
            ["{0} has an invalid value"] = "Полето „{0}“ има неважечка вредност",

            // input rules
            ["{0} is required"] = "Полето „{0}“ е задолжително",
            ["{0} can't be empty"] = "Полето „{0}“ не може да биде празно",
            ["{0} must be {1}-{2} characters"] = "Полето „{0}“ мора да има {1}-{2} знаци",
            ["{0} can be at most {1} characters"] = "Полето „{0}“ може да има најмногу {1} знаци",
            ["{0} can only contain letters, spaces, - and '"] = "Полето „{0}“ може да содржи само букви, празни места, - и '",
            ["{0} must be {1}-{2} characters and include a letter and a number"] = "Полето „{0}“ мора да има {1}-{2} знаци, со барем една буква и една цифра",
            ["Email is required"] = "Внесете е-пошта",
            ["Please enter a valid email address"] = "Внесете важечка адреса за е-пошта",
            ["Phone number is required"] = "Внесете телефонски број",
            ["Please enter a valid phone number ({0}-{1} digits, e.g. 070 123 456)"] = "Внесете важечки телефонски број ({0}-{1} цифри, на пр. 070 123 456)",
            ["Date of birth can't be in the future"] = "Датумот на раѓање не може да биде во иднина",
            ["You must be at least {0} years old to register"] = "За да се регистрирате, мора да имате најмалку {0} години",
            ["Please enter a valid date of birth"] = "Внесете важечки датум на раѓање",
            ["Please choose a gender"] = "Изберете пол",
            ["Seats must be between {0} and {1}"] = "Бројот на места мора да биде меѓу {0} и {1}",
            ["Free seats must be between 0 and {0}"] = "Бројот на слободни места мора да биде меѓу 0 и {0}",
            ["Price per seat must be a whole number of denars between {0} and {1}"] = "Цената по место мора да биде цел број денари меѓу {0} и {1}",
            ["Departure must be at least {0} minutes from now"] = "Поаѓањето мора да биде најмалку {0} минути од сега",
            ["Departure can be at most {0} months ahead"] = "Поаѓањето може да биде најмногу {0} месеци однапред",
            ["Car year must be between {0} and {1}"] = "Годината на автомобилот мора да биде меѓу {0} и {1}",
            ["License plate is required"] = "Внесете регистарска табличка",
            ["License plate must be {0}-{1} letters and digits (spaces and - allowed), e.g. SK 1234 AB"] = "Регистарската табличка мора да има {0}-{1} букви и цифри (дозволени се празни места и -), на пр. SK 1234 AB",
            ["You can add at most {0} offline passengers"] = "Може да додадете најмногу {0} патници без сметка",

            // accounts
            ["User not found"] = "Корисникот не е пронајден",
            ["User already exists"] = "Веќе постои корисник со оваа е-пошта",
            ["Please confirm your email address first. Check your inbox, or press \"Resend email\" at the top of the page."] = "Прво потврдете ја вашата е-пошта. Проверете го сандачето или притиснете „Испрати повторно“ на врвот на страницата.",
            ["Your email is already confirmed"] = "Вашата е-пошта е веќе потврдена",
            ["We couldn't send the email right now. Please try again in a few minutes."] = "Пораката не може да се испрати во моментов. Обидете се повторно за неколку минути.",
            ["We sent a new confirmation link to {0}."] = "Испративме нова врска за потврда на {0}.",
            ["We just sent you an email. Please wait a minute before asking for another one."] = "Штотуку ви испративме порака. Почекајте една минута пред да побарате нова.",
            ["You asked for too many emails. Please try again in an hour."] = "Побаравте премногу пораки. Обидете се повторно за еден час.",
            ["Your email is confirmed. You can now create rides and request seats."] = "Вашата е-пошта е потврдена. Сега може да објавувате возења и да барате места.",
            ["If an account exists for that email, we sent a link to reset the password. Check your inbox and spam folder."] = "Ако постои сметка со таа е-пошта, испративме врска за нова лозинка. Проверете го сандачето и папката за спам.",
            ["Your password was changed. You can now log in with the new password."] = "Лозинката е сменета. Сега може да се најавите со новата лозинка.",
            ["This account has been suspended. Please contact Ride Fixer support."] = "Оваа сметка е суспендирана. Контактирајте ја поддршката на Ride Fixer.",
            ["This account is suspended until {0}. Please contact Ride Fixer support if you have questions."] = "Оваа сметка е суспендирана до {0}. Ако имате прашања, контактирајте ја поддршката на Ride Fixer.",
            ["This link is invalid or has expired. Please ask for a new one."] = "Врската е неважечка или истечена. Побарајте нова.",
            ["Password is incorrect"] = "Лозинката не е точна",
            ["Current password is incorrect"] = "Тековната лозинка не е точна",
            ["The new password must be different from the current one"] = "Новата лозинка мора да се разликува од тековната",
            ["File is required"] = "Изберете датотека",
            ["The image must be 5 MB or smaller"] = "Сликата може да биде најмногу 5 MB",
            ["Please upload a JPG, PNG or WEBP image"] = "Прикачете слика во формат JPG, PNG или WEBP",

            // demo
            ["The demo is not available"] = "Демото не е достапно",
            ["The demo is not available right now"] = "Демото не е достапно во моментов",
            ["Unknown demo account"] = "Непозната демо-сметка",
            ["Not a demo account"] = "Ова не е демо-сметка",
            ["The demo accounts can't change their photo. Create your own account to try this."] = "Демо-сметките не може да ја менуваат сликата. Создадете своја сметка за да го пробате ова.",

            // rides
            ["Ride not found"] = "Возењето не е пронајдено",
            ["Not your ride"] = "Ова не е ваше возење",
            ["Driver not found"] = "Возачот не е пронајден",
            ["From and To cities must be different"] = "Градот на поаѓање и дестинацијата мора да се различни",
            ["Please choose both cities from the list"] = "Изберете ги двата града од листата",
            ["Only driver can activate ride"] = "Само возачот може да го објави возењето",
            ["Ride cannot be activated"] = "Возењето не може да се објави",
            ["Only driver can edit seats"] = "Само возачот може да го менува бројот на места",
            ["Cannot edit seats for this ride"] = "Бројот на места за ова возење не може да се менува",
            ["Only driver can edit ride"] = "Само возачот може да го менува возењето",
            ["Cannot edit this ride"] = "Ова возење не може да се менува",
            ["Unknown driver gender"] = "Непознат пол на возачот",
            ["Minimum seats must be at least 1"] = "Минималниот број места мора да биде барем 1",
            ["Maximum price must be greater than 0"] = "Максималната цена мора да биде поголема од 0",
            ["Driver rating must be between 1 and 5"] = "Оценката на возачот мора да биде меѓу 1 и 5",
            ["Ride not completed"] = "Возењето не е завршено",
            ["Ride is not completed"] = "Возењето не е завршено",
            ["Only driver can complete ride"] = "Само возачот може да го заврши возењето",
            ["Only active rides can be completed"] = "Само активни возења може да се завршат",
            ["Only driver can cancel ride"] = "Само возачот може да го откаже возењето",
            ["Completed ride cannot be cancelled"] = "Завршено возење не може да се откаже",
            ["Ride already cancelled"] = "Возењето е веќе откажано",

            // seat requests
            ["Ride is not active"] = "Возењето не е активно",
            ["You cannot request your own ride"] = "Не може да барате место во сопственото возење",
            ["You can't request a seat on this ride"] = "Не може да барате место во ова возење",
            ["Ride already requested"] = "Веќе побаравте место во ова возење",
            ["This ride is full. Join the waiting list instead."] = "Ова возење е пополнето. Пријавете се на листата на чекање.",
            ["Ride request not found"] = "Барањето не е пронајдено",
            ["Only driver can accept requests"] = "Само возачот може да прифаќа барања",
            ["Ride request already processed"] = "Барањето е веќе обработено",
            ["No seats available"] = "Нема слободни места",
            ["This passenger can't join this ride"] = "Овој патник не може да се приклучи на возењето",
            ["You can only cancel your own request"] = "Може да ги откажете само вашите барања",
            ["Cannot cancel rejected request"] = "Одбиено барање не може да се откаже",
            ["Cannot cancel request for completed ride"] = "Не може да се откаже барање за завршено возење",
            ["Cannot cancel request for cancelled ride"] = "Не може да се откаже барање за откажано возење",
            ["This request was just changed. Please refresh and try again."] = "Барањето штотуку беше променето. Освежете ја страницата и обидете се повторно.",
            ["Only driver can cancel this request"] = "Само возачот може да го откаже ова барање",
            ["Only accepted requests can be cancelled by driver"] = "Возачот може да откаже само прифатени барања",
            ["This passenger already left the ride."] = "Овој патник веќе се откажа од возењето.",
            ["Only driver can reject requests"] = "Само возачот може да одбива барања",

            // waiting lists, alerts, chat
            ["This ride is no longer available"] = "Ова возење повеќе не е достапно",
            ["You can't join the waiting list of your own ride"] = "Не може да се пријавите на листата на чекање за сопственото возење",
            ["You already requested this ride"] = "Веќе побаравте место во ова возење",
            ["This ride has free seats. Request a seat instead."] = "Ова возење има слободни места. Побарајте место.",
            ["You can't join the waiting list for this ride"] = "Не може да се пријавите на листата на чекање за ова возење",
            ["You are not on the waiting list for this ride"] = "Не сте на листата на чекање за ова возење",
            ["The date is in the past"] = "Датумот е во минатото",
            ["You already have this alert"] = "Веќе го имате ова известување",
            ["You can have at most {0} ride alerts. Delete one in My journeys → Ride alerts."] = "Може да имате најмногу {0} известувања за возења. Избришете едно во Мои патувања → Известувања за возења.",
            ["Ride alert not found"] = "Известувањето не е пронајдено",
            ["Notification not found"] = "Известувањето не е пронајдено",
            ["You are not part of this ride"] = "Не сте дел од ова возење",

            // ratings, reports, blocks, cars
            ["Score must be between 1 and 5"] = "Оценката мора да биде меѓу 1 и 5",
            ["Ratings allowed only for completed rides"] = "Може да се оценуваат само завршени возења",
            ["You did not participate in this ride"] = "Не учествувавте во ова возење",
            ["Rated user did not participate in this ride"] = "Оценетиот корисник не учествувал во ова возење",
            ["You cannot rate yourself"] = "Не може да се оцените себеси",
            ["You already rated this user"] = "Веќе го оценивте овој корисник",
            ["Please choose a reason"] = "Изберете причина",
            ["The comment can be at most {0} characters"] = "Коментарот може да има најмногу {0} знаци",
            ["Please describe what happened"] = "Опишете што се случи",
            ["You can't report yourself"] = "Не може да се пријавите себеси",
            ["You already reported this user. Our team will review it."] = "Веќе го пријавивте овој корисник. Нашиот тим ќе ја разгледа пријавата.",
            ["A report can be resolved or dismissed"] = "Пријавата може да се реши или да се отфрли",
            ["Report not found"] = "Пријавата не е пронајдена",
            ["This report was already closed"] = "Пријавата е веќе затворена",
            ["You can't block yourself"] = "Не може да се блокирате себеси",
            ["You can save at most {0} cars"] = "Може да зачувате најмногу {0} автомобили",
            ["You already saved a car with this license plate"] = "Веќе имате зачувано автомобил со оваа табличка",
            ["This car could not be saved. Please try again."] = "Автомобилот не може да се зачува. Обидете се повторно.",
            ["Car not found"] = "Автомобилот не е пронајден"
        };

        // Notifications are saved in English and translated when they are read, so switching the
        // language also changes the ones already in the list. (What an admin writes stays as it is.)
        public static readonly IReadOnlyDictionary<string, string> Notifications = new Dictionary<string, string>
        {
            ["{0} requested a seat on {1}"] = "{0} бара место за возењето {1}",
            ["{0} accepted your request for {1}"] = "{0} го прифати вашето барање за {1}",
            ["Your request for {0} was declined"] = "Вашето барање за {0} е одбиено",
            ["{0} left your ride {1}"] = "{0} се откажа од вашето возење {1}",
            ["{0} cancelled their request for {1}"] = "{0} го откажа барањето за {1}",
            ["You were removed from the ride {0}"] = "Отстранети сте од возењето {0}",
            ["A passenger left your ride {0} (their account was closed)"] = "Патник се откажа од вашето возење {0} (сметката е затворена)",
            ["Ride Fixer support removed {0} from your ride {1}"] = "Поддршката на Ride Fixer го отстрани патникот {0} од вашето возење {1}",

            ["Your ride {0} is complete. Rate your driver!"] = "Возењето {0} е завршено. Оценете го возачот!",
            ["Your ride {0} was marked complete automatically. Rate your passengers!"] = "Возењето {0} е автоматски означено како завршено. Оценете ги патниците!",
            ["Your ride {0} was marked complete automatically."] = "Возењето {0} е автоматски означено како завршено.",
            ["The ride {0} expired before your request was accepted"] = "Возењето {0} истече пред да биде прифатено вашето барање",
            ["Your ride {0} was cancelled automatically because it was never published"] = "Возењето {0} е автоматски откажано бидејќи не беше објавено",
            ["Your ride {0} was cancelled automatically because no passengers joined"] = "Возењето {0} е автоматски откажано бидејќи немаше патници",
            ["The ride {0} was cancelled by the driver"] = "Возачот го откажа возењето {0}",
            ["The ride {0} was cancelled because the driver's account was closed"] = "Возењето {0} е откажано бидејќи сметката на возачот е затворена",
            ["The ride {0} was cancelled by Ride Fixer support."] = "Поддршката на Ride Fixer го откажа возењето {0}.",
            ["The ride {0} was cancelled by Ride Fixer support. Reason: {1}"] = "Поддршката на Ride Fixer го откажа возењето {0}. Причина: {1}",
            ["Reminder: your ride {0} leaves at {1}"] = "Потсетник: вашето возење {0} тргнува во {1}",

            ["New ride {0} on {1} at {2} · {3} MKD"] = "Ново возење {0} на {1} во {2} · {3} ден.",
            ["A seat opened up on {0} ({1} at {2}). Request it now, first come, first served."] = "Се ослободи место за {0} ({1} во {2}). Побарајте го веднаш, го добива првиот што ќе го побара.",
            ["The ride {0} you were waiting for was cancelled"] = "Возењето {0} на кое чекавте е откажано",
            ["The ride {0} you were waiting for was removed"] = "Возењето {0} на кое чекавте е отстрането",

            ["Thanks for your report about {0}. Our team has reviewed it."] = "Ви благодариме за пријавата за {0}. Нашиот тим ја разгледа.",
            ["Your suspension has ended. Your account is active again."] = "Суспензијата заврши. Вашата сметка е повторно активна."
        };

        // "Sat 26 Dec" -> "саб 26 дек"
        public static readonly IReadOnlyDictionary<string, string> DateWords = new Dictionary<string, string>
        {
            ["Mon"] = "пон", ["Tue"] = "вто", ["Wed"] = "сре", ["Thu"] = "чет", ["Fri"] = "пет", ["Sat"] = "саб", ["Sun"] = "нед",
            ["Jan"] = "јан", ["Feb"] = "фев", ["Mar"] = "мар", ["Apr"] = "апр", ["May"] = "мај", ["Jun"] = "јун",
            ["Jul"] = "јул", ["Aug"] = "авг", ["Sep"] = "сеп", ["Sept"] = "сеп", ["Oct"] = "окт", ["Nov"] = "ное", ["Dec"] = "дек"
        };
    }
}
