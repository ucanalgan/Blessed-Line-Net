"use strict";

const languages = {
  tr: ["Türkçe", "Dil", "İnternet kullanımını takip et.", "Hızları, toplam veriyi ve kalan kotayı tek pencerede gör. İstersen kota dolunca Wi‑Fi otomatik kapansın.", "İşletim sistemini seç", "Windows 11 ve 64 bit Windows 10 için taşınabilir paket.", "32 bit Windows 10 için taşınabilir paket.", "Önizleme", "Debian ve Ubuntu için ağ sayacı. Python 3 ve Tk gerekir.", "İndir", "Sürüm notları", "GitHub projesi",
    "Windows için indir", "Kotanı takip eder", "Her ağın kendi sayacı var: günlük, aylık ya da elle yenilenir.", "Erkenden uyarır", "Kota bu hızla erken bitecekse tahmini tarihi söyler.", "Uygulamaları ayırır", "Hangi program ne kadar indiriyor, canlı gör.", "Denetim verir", "Bir uygulamanın internetini kes ya da ona sınır koy.", "Ada", "Küçülttüğünde ekranın üstünde duran cam ada. Tıklayınca açılır; tam ekran oyun ve filmlerde kendiliğinden kalkar.", "Windows 10 ve 11 için kurulum programı. Yönetici izni istemez.", "Görseller örnek verilerle hazırlandı."],
  en: ["English", "Language", "Track your internet usage.", "See speeds, total usage and remaining quota in one window. Optionally turn off Wi‑Fi when you reach the quota.", "Choose your operating system", "Portable package for Windows 11 and 64-bit Windows 10.", "Portable package for 32-bit Windows 10.", "Preview", "Network monitor for Debian and Ubuntu. Requires Python 3 and Tk.", "Download", "Release notes", "GitHub project",
    "Download for Windows", "Tracks your quota", "Each network has its own counter, renewed daily, monthly or by hand.", "Warns you early", "Tells you the estimated date when a quota is on course to run out too soon.", "Tells apps apart", "See live how much each program downloads.", "Gives you control", "Cut an application’s internet access or set a limit for it.", "Island", "A glass island at the top of the screen while minimized. Click to open it. It steps aside for full-screen games and films.", "Setup program for Windows 10 and 11. No administrator permission needed.", "Pictures use sample data."],
  zh: ["简体中文", "语言", "追踪网络用量。", "在同一窗口查看速度、总用量和剩余限额。达到限额时可自动关闭 Wi‑Fi。", "选择操作系统", "适用于 Windows 11 和 64 位 Windows 10 的便携包。", "适用于 32 位 Windows 10 的便携包。", "预览版", "适用于 Debian 和 Ubuntu 的网络监控工具。需要 Python 3 和 Tk。", "下载", "版本说明", "GitHub 项目",
    "下载 Windows 版", "追踪限额", "每个网络都有自己的计数器，可按日、按月或手动重置。", "提前提醒", "如果限额可能提前用完，会告诉你预计日期。", "区分应用", "实时查看每个程序的下载量。", "由你掌控", "切断某个应用的网络，或为它设置上限。", "玻璃岛", "最小化后停在屏幕顶部的玻璃岛。单击展开，全屏游戏和电影时自动让开。", "适用于 Windows 10 和 11 的安装程序，无需管理员权限。", "图片使用示例数据。"],
  hi: ["हिन्दी", "भाषा", "इंटरनेट उपयोग पर नज़र रखें।", "एक विंडो में गति, कुल उपयोग और बचा कोटा देखें। चाहें तो कोटा पूरा होने पर Wi‑Fi अपने आप बंद करें।", "अपना ऑपरेटिंग सिस्टम चुनें", "Windows 11 और 64-बिट Windows 10 का पोर्टेबल पैकेज।", "32-बिट Windows 10 का पोर्टेबल पैकेज।", "पूर्वावलोकन", "Debian और Ubuntu के लिए नेटवर्क मॉनिटर। Python 3 और Tk ज़रूरी हैं।", "डाउनलोड करें", "रिलीज़ नोट्स", "GitHub प्रोजेक्ट",
    "Windows के लिए डाउनलोड करें", "कोटे पर नज़र", "हर नेटवर्क का अपना काउंटर: रोज़, हर महीने या हाथ से रीसेट।", "पहले से चेतावनी", "कोटा जल्दी ख़त्म होने वाला हो तो अनुमानित तारीख़ बताता है।", "ऐप अलग-अलग", "हर प्रोग्राम कितना डाउनलोड कर रहा है, लाइव देखें।", "नियंत्रण आपका", "किसी ऐप का इंटरनेट बंद करें या उसकी सीमा तय करें।", "आइलैंड", "छोटा करने पर स्क्रीन के ऊपर रहने वाला काँच का आइलैंड। क्लिक से खुलता है, फ़ुल-स्क्रीन गेम और फ़िल्म में हट जाता है।", "Windows 10 और 11 का सेटअप प्रोग्राम। व्यवस्थापक अनुमति ज़रूरी नहीं।", "चित्रों में नमूना डेटा है।"],
  es: ["Español", "Idioma", "Controla tu uso de internet.", "Consulta la velocidad, el uso total y la cuota restante en una ventana. Puedes apagar Wi‑Fi al alcanzar la cuota.", "Elige tu sistema operativo", "Paquete portátil para Windows 11 y Windows 10 de 64 bits.", "Paquete portátil para Windows 10 de 32 bits.", "Vista previa", "Monitor de red para Debian y Ubuntu. Requiere Python 3 y Tk.", "Descargar", "Notas de la versión", "Proyecto en GitHub",
    "Descargar para Windows", "Controla tu cuota", "Cada red tiene su contador, con renovación diaria, mensual o manual.", "Avisa con tiempo", "Indica la fecha estimada si la cuota se va a agotar antes de tiempo.", "Distingue las aplicaciones", "Mira en directo cuánto descarga cada programa.", "Tú decides", "Corta el acceso a internet de una aplicación o ponle un límite.", "Isla", "Una isla de cristal en lo alto de la pantalla al minimizar. Se abre con un clic y se aparta en juegos y películas a pantalla completa.", "Instalador para Windows 10 y 11. No requiere permisos de administrador.", "Las imágenes usan datos de ejemplo."],
  ar: ["العربية", "اللغة", "راقب استخدام الإنترنت.", "اطّلع على السرعة والاستخدام الإجمالي والحصة المتبقية في نافذة واحدة. يمكنك إيقاف Wi‑Fi عند بلوغ الحصة.", "اختر نظام التشغيل", "حزمة محمولة لنظام Windows 11 وWindows 10 ‏64 بت.", "حزمة محمولة لنظام Windows 10 ‏32 بت.", "معاينة", "مراقب شبكة لنظامي Debian وUbuntu. يتطلب Python 3 وTk.", "تنزيل", "ملاحظات الإصدار", "مشروع GitHub",
    "تنزيل لنظام Windows", "يتابع حصتك", "لكل شبكة عدّاد خاص يتجدد يوميًا أو شهريًا أو يدويًا.", "ينبّهك مبكرًا", "يخبرك بالتاريخ المتوقع إذا كانت الحصة ستنفد قبل أوانها.", "يميّز التطبيقات", "شاهد مباشرةً كم ينزّل كل برنامج.", "التحكم لك", "اقطع الإنترنت عن تطبيق أو ضع له حدًا.", "الجزيرة", "جزيرة زجاجية أعلى الشاشة عند التصغير. تُفتح بنقرة وتختفي أثناء الألعاب والأفلام بملء الشاشة.", "برنامج إعداد لنظامي Windows 10 و11. لا يحتاج إلى صلاحيات المسؤول.", "الصور تستخدم بيانات تجريبية."],
  fr: ["Français", "Langue", "Suivez votre consommation Internet.", "Consultez les débits, la consommation totale et le quota restant dans une fenêtre. Vous pouvez couper le Wi‑Fi au quota.", "Choisissez votre système", "Version portable pour Windows 11 et Windows 10 64 bits.", "Version portable pour Windows 10 32 bits.", "Aperçu", "Moniteur réseau pour Debian et Ubuntu. Python 3 et Tk sont requis.", "Télécharger", "Notes de version", "Projet GitHub",
    "Télécharger pour Windows", "Suit votre quota", "Chaque réseau a son compteur, renouvelé chaque jour, chaque mois ou à la main.", "Prévient à temps", "Indique la date estimée si le quota risque de s’épuiser trop tôt.", "Distingue les applications", "Voyez en direct ce que chaque programme télécharge.", "Vous gardez la main", "Coupez l’accès Internet d’une application ou fixez-lui une limite.", "Île", "Une île de verre en haut de l’écran une fois la fenêtre réduite. Un clic l’ouvre, et elle s’efface pour les jeux et films en plein écran.", "Programme d’installation pour Windows 10 et 11. Aucun droit d’administrateur requis.", "Les images utilisent des données d’exemple."],
  bn: ["বাংলা", "ভাষা", "ইন্টারনেট ব্যবহার দেখুন।", "এক উইন্ডোয় গতি, মোট ব্যবহার ও বাকি কোটা দেখুন। চাইলে কোটা পূর্ণ হলে Wi‑Fi বন্ধ হবে।", "অপারেটিং সিস্টেম বেছে নিন", "Windows 11 ও 64-বিট Windows 10-এর পোর্টেবল প্যাকেজ।", "32-বিট Windows 10-এর পোর্টেবল প্যাকেজ।", "প্রিভিউ", "Debian ও Ubuntu-র নেটওয়ার্ক মনিটর। Python 3 ও Tk প্রয়োজন।", "ডাউনলোড", "রিলিজ নোট", "GitHub প্রকল্প",
    "Windows-এর জন্য ডাউনলোড", "কোটার হিসাব রাখে", "প্রতিটি নেটওয়ার্কের আলাদা কাউন্টার: দৈনিক, মাসিক বা হাতে রিসেট।", "আগেই সতর্ক করে", "কোটা আগেভাগে শেষ হতে পারলে আনুমানিক তারিখ জানায়।", "অ্যাপ আলাদা করে", "কোন প্রোগ্রাম কত ডাউনলোড করছে, সরাসরি দেখুন।", "নিয়ন্ত্রণ আপনার", "কোনো অ্যাপের ইন্টারনেট বন্ধ করুন বা সীমা দিন।", "আইল্যান্ড", "ছোট করলে স্ক্রিনের উপরে থাকা কাচের আইল্যান্ড। ক্লিকে খোলে, পূর্ণ-পর্দার গেম ও ছবিতে সরে যায়।", "Windows 10 ও 11-এর সেটআপ প্রোগ্রাম। প্রশাসকের অনুমতি লাগে না।", "ছবিতে নমুনা তথ্য আছে।"],
  pt: ["Português", "Idioma", "Acompanhe seu uso da internet.", "Veja as velocidades, o uso total e a cota restante em uma janela. Você pode desligar o Wi‑Fi ao atingir a cota.", "Escolha seu sistema operacional", "Pacote portátil para Windows 11 e Windows 10 de 64 bits.", "Pacote portátil para Windows 10 de 32 bits.", "Prévia", "Monitor de rede para Debian e Ubuntu. Requer Python 3 e Tk.", "Baixar", "Notas da versão", "Projeto no GitHub",
    "Baixar para Windows", "Acompanha sua cota", "Cada rede tem seu contador, renovado por dia, por mês ou manualmente.", "Avisa com antecedência", "Informa a data estimada se a cota for acabar antes da hora.", "Separa os aplicativos", "Veja ao vivo quanto cada programa baixa.", "Você no controle", "Corte a internet de um aplicativo ou defina um limite para ele.", "Ilha", "Uma ilha de vidro no topo da tela ao minimizar. Abre com um clique e sai de cena em jogos e filmes em tela cheia.", "Instalador para Windows 10 e 11. Não exige permissão de administrador.", "As imagens usam dados de exemplo."],
  ru: ["Русский", "Язык", "Следите за расходом интернета.", "Скорость, общий расход и остаток лимита в одном окне. При достижении лимита можно выключить Wi‑Fi.", "Выберите операционную систему", "Переносимый пакет для Windows 11 и 64-разрядной Windows 10.", "Переносимый пакет для 32-разрядной Windows 10.", "Предварительная версия", "Монитор сети для Debian и Ubuntu. Нужны Python 3 и Tk.", "Скачать", "Примечания к выпуску", "Проект на GitHub",
    "Скачать для Windows", "Следит за лимитом", "У каждой сети свой счётчик: обновляется ежедневно, ежемесячно или вручную.", "Предупреждает заранее", "Сообщает примерную дату, если лимит может закончиться раньше срока.", "Различает приложения", "Смотрите в реальном времени, сколько загружает каждая программа.", "Управление за вами", "Отключите приложению интернет или задайте ему ограничение.", "Остров", "Стеклянный остров у верхнего края экрана в свёрнутом виде. Открывается щелчком и уходит при полноэкранных играх и фильмах.", "Программа установки для Windows 10 и 11. Права администратора не нужны.", "На изображениях показаны примерные данные."],
  ur: ["اردو", "زبان", "انٹرنیٹ کے استعمال پر نظر رکھیں۔", "رفتار، کل استعمال اور باقی کوٹا ایک ونڈو میں دیکھیں۔ چاہیں تو کوٹا پورا ہونے پر Wi‑Fi بند ہو جائے گا۔", "اپنا آپریٹنگ سسٹم منتخب کریں", "Windows 11 اور 64 بٹ Windows 10 کے لیے پورٹیبل پیکیج۔", "32 بٹ Windows 10 کے لیے پورٹیبل پیکیج۔", "پیش منظر", "Debian اور Ubuntu کے لیے نیٹ ورک مانیٹر۔ Python 3 اور Tk درکار ہیں۔", "ڈاؤن لوڈ", "ریلیز کی تفصیل", "GitHub منصوبہ",
    "Windows کے لیے ڈاؤن لوڈ", "کوٹے پر نظر", "ہر نیٹ ورک کا اپنا کاؤنٹر: روزانہ، ماہانہ یا ہاتھ سے ری سیٹ۔", "پہلے سے خبردار", "کوٹا جلد ختم ہونے والا ہو تو متوقع تاریخ بتاتا ہے۔", "ایپس الگ الگ", "دیکھیں کہ ہر پروگرام کتنا ڈاؤن لوڈ کر رہا ہے۔", "اختیار آپ کا", "کسی ایپ کا انٹرنیٹ بند کریں یا اس کی حد مقرر کریں۔", "آئی لینڈ", "چھوٹا کرنے پر اسکرین کے اوپر رہنے والا شیشے کا آئی لینڈ۔ کلک سے کھلتا ہے اور فل اسکرین گیم اور فلم میں ہٹ جاتا ہے۔", "Windows 10 اور 11 کا سیٹ اپ پروگرام۔ منتظم کی اجازت درکار نہیں۔", "تصاویر میں نمونے کا ڈیٹا ہے۔"],
};

const fields = ["nativeName", "language", "title", "intro", "downloads", "x64", "x86", "linuxTitle", "linux", "download", "release", "source",
  "main", "quotaTitle", "quota", "earlyTitle", "early", "appsTitle", "apps", "controlTitle", "control", "islandTitle", "island", "setup", "sample"];
const selector = document.getElementById("language");
const quick = [...document.querySelectorAll("[data-language]")];
selector.replaceChildren(...Object.entries(languages).map(([code, entries]) => new Option(entries[0], code)));

function setLanguage(code) {
  const copy = Object.fromEntries(fields.map((key, i) => [key, languages[code][i]]));
  document.documentElement.lang = code;
  document.documentElement.dir = ["ar", "ur"].includes(code) ? "rtl" : "ltr";
  selector.value = code;
  // The two buttons already say Turkish and English.
  selector.classList.toggle("quiet", quick.some(button => button.dataset.language === code));
  for (const button of quick) button.setAttribute("aria-pressed", button.dataset.language === code);
  for (const item of document.querySelectorAll("[data-copy]")) item.textContent = copy[item.dataset.copy];
  // The app was photographed in Turkish and in English.
  const pictures = code === "tr" ? "tr" : "en";
  for (const picture of document.querySelectorAll("[data-picture]")) {
    const source = `./gallery/${picture.dataset.picture.replace("*", pictures)}`;
    if (picture.getAttribute("src") !== source) picture.src = source;
  }
  for (const card of document.querySelectorAll(".card")) {
    card.querySelector(".download").setAttribute("aria-label", `${copy.download} • ${card.querySelector(".platform").textContent} ${card.querySelector("h3").textContent}`);
  }
}

function choose(code) {
  url.searchParams.set("lang", code);
  history.replaceState(null, "", url);
  setLanguage(code);
}

const url = new URL(window.location);
setLanguage([url.searchParams.get("lang"), ...navigator.languages, "en"]
  .map(value => value?.toLowerCase().split("-")[0])
  .find(value => Object.hasOwn(languages, value)));
selector.addEventListener("change", () => choose(selector.value));
for (const button of quick) button.addEventListener("click", () => choose(button.dataset.language));
