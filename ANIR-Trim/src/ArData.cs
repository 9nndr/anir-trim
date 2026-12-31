using System;
using System.Collections.Generic;

namespace AnirTrim
{
    /// <summary>Arabic titles and explanations for every row. Ids and technical names stay as Windows has them.</summary>
    public static class ArData
    {
        // Title, What, Effect, Note, Undo  (empty = keep the English field)
        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, string[]> K = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        static void A(string id, string title, string what)
        {
            T[id] = new string[] { title, what, "", "", "" };
        }

        static void A(string id, string title, string what, string effect)
        {
            T[id] = new string[] { title, what, effect, "", "" };
        }

        static void A(string id, string title, string what, string effect, string note)
        {
            T[id] = new string[] { title, what, effect, note, "" };
        }

        static void A(string id, string title, string what, string effect, string note, string undo)
        {
            T[id] = new string[] { title, what, effect, note, undo };
        }

        static void Kept(string englishTitle, string title, string why)
        {
            K[englishTitle] = new string[] { title, why };
        }

        static ArData()
        {
            // ------------------------------------------------ privacy
            A("telemetry-min",
                "أقل قدر من بيانات التشخيص",
                "إعداد ويندوز اللي بيحدد كمية بيانات التشخيص اللي بتتبعت لمايكروسوفت.",
                "بيبعت أقل قدر النسخة دي بتسمح بيه. نسخ Home بتفضل تبعت الحد الأساسي. التحديثات و Defender مش بيتأثروا.",
                "بعض النسخ بتتجاهل أقل مستوى وتفضل على Basic.");

            A("svc-diagtrack",
                "خدمة رفع التليمتري (DiagTrack)",
                "Connected User Experiences and Telemetry: الخدمة اللي بترفع بيانات التشخيص وبتكتبها على القرص.",
                "الرفع بيقف. Feedback Hub بيبطل يشتغل. Windows Update و Defender شغالين عادي.");

            A("svc-wap",
                "خدمة رسائل إدارة الأجهزة (dmwappushservice)",
                "WAP push لتوجيه رسائل إدارة الأجهزة والتشخيص.",
                "مش بيأثر على حاجة في جهاز مكتبي. إدارة أجهزة الشركات بتقف.");

            A("feedback-notifications",
                "إيقاف طلبات الفيدباك",
                "الإعداد اللي ورا رسائل «ابعتلنا رأيك».",
                "ويندوز بيبطل يطلب منك تقييم. مفيش حاجة تانية بتتغير.");

            A("tasks-telemetry",
                "المهام المجدولة اللي بتفحص وتبعت",
                "فحص التوافق، وبرنامج تحسين التجربة (CEIP)، وتشخيص القرص، ومهام رفع الفيدباك.",
                "المهام دي بتبطل تشتغل في الخلفية. أغلبها بيشتغل وقت السكون، فالمكسب صغير بس حقيقي على هارد ديسك.",
                "",
                "الرجوع بيرجّع تشغيل المهام دي.");

            A("activity-history",
                "سجل النشاط و Timeline",
                "سجل البرامج والملفات اللي بتفتحها، ورفعه لحساب مايكروسوفت.",
                "Timeline بيفضل فاضي ومفيش رفع. ويندوز لسه فاكر الملفات الأخيرة لما البرامج تطلبها.");

            A("advertising-id",
                "معرّف الإعلانات",
                "المعرّف اللي البرامج بتستخدمه لتصنيفك للإعلانات.",
                "البرامج بتاخد معرّف صفري بدل معرّفك.");

            A("typing-insights",
                "تعلّم الكتابة والخط",
                "ويندوز بيتعلم كتابتك وخطك علشان يحسّن الاقتراحات.",
                "بيبطّل يجمع. اقتراحات الكيبورد اللمسي بتبقى أضعف.");

            A("wer",
                "تقارير أخطاء ويندوز",
                "الخدمة والمهمة اللي بيجمعوا تقارير الأعطال.",
                "البرامج اللي بتقع مش هتسيب تقرير. على جهاز شخصي التقرير مش بيصلّح حاجة، بس أي حد بيساعدك بيفقد اللوج.",
                "",
                "الرجوع بيرجّع الخدمة والمهمة.");

            // ------------------------------------------------ ads
            A("consumer-features",
                "منع ويندوز من تنزيل برامج من عنده",
                "سياسة تجربة المستهلك: برامج مقترحة بتتسطّب لوحدها، وشاشات «خلّينا نكمّل الإعداد».",
                "مفيش تطبيقات بتتسطّب لوحدها ومفيش إزعاج. ويندوز شغال زي ما هو.");

            A("start-suggestions",
                "الاقتراحات والنصائح في Start",
                "مفاتيح المحتوى اللي ورا التطبيقات المقترحة في Start، والنصائح، والنص الدعائي على شاشة القفل.",
                "Start بيبطل يقترح تطبيقات مش مسطّبة. شاشة القفل بتفضل صورتها وتفقد الإعلانات.");

            A("explorer-ads",
                "الإعلانات جوه File Explorer",
                "إعلانات OneDrive و Office اللي بتظهر فوق ملفاتك.",
                "بتختفي. مفيش حاجة تانية في File Explorer بتتغير.");

            A("store-auto-update",
                "إيقاف تحديث تطبيقات المتجر لوحدها",
                "التحديث التلقائي لتطبيقات Microsoft Store.",
                "تطبيقات المتجر بتبطّل تتحدث في الخلفية. بتحدّثها بنفسك من Store ثم Library ثم Get updates. تحديثات الأمان بتاعتهم بتستنى.",
                "",
                "الرجوع بيرجّع التحديث التلقائي.");

            // ------------------------------------------------ search
            A("web-search",
                "من غير نتايج ويب في بحث Start",
                "نتايج Bing و Cortana جوه مربع البحث في Start.",
                "البحث بيدوّر في الجهاز بس. النتايج بترجع أسرع، وده بتحسّه على قرص بطيء.");

            A("news-interests",
                "زر الطقس والأخبار على شريط المهام",
                "خلاصة الأخبار والطقس اللي بتقعد على شريط المهام وبتنزّل مواضيع طول اليوم.",
                "الزر بيختفي والتنزيل بيقف. تطبيق الطقس، لو سيبته، لسه شغال.",
                "بيشتغل على ويندوز ١٠ إصدار ٢٠٠٤ وأحدث.");

            A("search-suggestions",
                "من غير اقتراحات في مربع البحث",
                "قائمة الاقتراحات اللي بتظهر وأنت بتكتب في مربع بحث شريط المهام.",
                "بيبطّل يتصل بمايكروسوفت وأنت بتكتب. نتايجك العادية لسه بتظهر.");

            A("background-apps",
                "تطبيقات المتجر متشتغلش في الخلفية",
                "المفتاح العام لنشاط تطبيقات المتجر في الخلفية.",
                "بتبطّل تصحى وهي مقفولة. بعضها، زي Mail، بيبطّل ينبّهك لحد ما تفتحه.");

            // ------------------------------------------------ services
            A("svc-wmpnet", "مشاركة مكتبة Windows Media Player", "WMPNetworkSvc: بيشارك مكتبة الميديا على الشبكة.",
                "مشاركة الميديا بتقف. تشغيل الملفات المحلية مش بيتأثر.", "", S.SvcUndo);
            A("svc-remote-registry", "Remote Registry", "بيسمح لأجهزة تانية تقرا وتغيّر رجستري الجهاز.",
                "الوصول للرجستري من برّه بيقف. مفيش حاجة محلية بتستخدمه.", "", S.SvcUndo);
            A("svc-fax", "الفاكس", "إرسال واستقبال الفاكسات.", "الفاكس بيقف. تقريبًا محدش بيستخدمه.", "", S.SvcUndo);
            A("svc-retaildemo", "وضع العرض في المحلات", "وضع العرض المخصص لأجهزة المحلات.",
                "مفيش حاجة. بيهم في جهاز معروض في محل بس.", "", S.SvcUndo);
            A("svc-maps", "تنزيل الخرايط أوفلاين", "MapsBroker: بينزّل بيانات الخرايط في الخلفية لتطبيق Maps.",
                "الخرايط أوفلاين بتبطّل تتحدث. تطبيق Maps في قايمة الإزالة أصلًا.", "", S.SvcUndo);
            A("svc-phone", "خدمة التليفون", "PhoneSvc: دعم الاتصال لتطبيق Your Phone.",
                "Your Phone بيبطّل يتصل. مفيش حاجة تانية بتستخدمه.", "", S.SvcUndo);

            A("svc-geolocation", "خدمة الموقع (Geolocation)", "الخدمة اللي بتدي البرامج موقعك.",
                "البرامج مش هتعرف موقعك. الطقس والخرايط هيستخدموا مدينة بتكتبها.",
                "", S.SvcUndo);

            A("svc-wsearch", "مفهرس البحث (WSearch)",
                "الفهرسة اللي بتقرا ملفاتك علشان البحث يلاقي كلام جواها.",
                "البحث باسم الملف لسه شغال؛ البحث جوه المستندات بيقف. توفير كبير على القرص، وده أكتر واحد يستحق التجربة لو الجهاز دايمًا مشغول.",
                "",
                "الرجوع بيشغّل الخدمة تاني؛ الفهرس بيتبني لوحده على مدى ساعات.");

            // ------------------------------------------------ apps
            A("app-weather", "الطقس", "تطبيق طقس MSN.");
            A("app-news", "الأخبار", "تطبيق أخبار MSN.");
            A("app-gethelp", "Get Help", "تطبيق دعم بيفتح صفحة ويب.");
            A("app-tips", "Tips", "نصائح ويندوز وفيديوهات شرح.");
            A("app-officehub", "Office Hub", "إعلان لـ Office، مش Office نفسه.");
            A("app-solitaire", "Solitaire Collection", "لعبة كوتشينة عليها إعلانات.");
            A("app-3dviewer", "3D Viewer", "بيفتح ملفات الموديلات ثلاثية الأبعاد. تطبيق ويندوز، قليل الاستخدام.");
            A("app-paint3d", "Paint 3D", "نسخة الـ3D من الرسام، منفصلة عن الرسام العادي.");
            A("app-mixedreality", "Mixed Reality Portal", "لنظارات الواقع الافتراضي.");
            A("app-oneconnect", "باقات نت مدفوعة", "بيشتري باقات نت للموبايل من الكمبيوتر.");
            A("app-wallet", "Wallet", "بيخزّن بيانات الدفع. نسخة ويندوز ١٠ منه اتقفلت.");
            A("app-print3d", "Print 3D", "بيبعت موديلات لطابعة 3D.");
            A("app-yourphone", "Your Phone", "بيعرض موبايلك على الكمبيوتر.");
            A("app-people", "People", "دفتر جهات اتصال. Mail و Calendar مش محتاجينه دلوقتي.");
            A("app-todos", "To Do", "تطبيق Microsoft To Do. قوايمك بتفضل في حسابك.");
            A("app-feedback", "Feedback Hub", "بيبعت رأيك لمايكروسوفت.");
            A("app-maps", "الخرايط", "تطبيق الخرايط أوفلاين.");
            A("app-skype", "Skype (نسخة المتجر)", "نسخة Skype من المتجر. نسخة الموقع منفصلة.");
            A("app-teams", "Teams (الشخصي)", "تطبيق Teams الشخصي اللي ويندوز ١٠ بيسطّبه لك.");
            A("app-teams2", "Teams (الشخصي، اسم تاني)", "نفس التطبيق باسم الحزمة الأحدث.");
            A("app-cortana", "Cortana", "تطبيق Cortana. مايكروسوفت قفلته.");
            A("app-movies", "الأفلام والتلفزيون", "بيشغّل أفلام اشتريتها من مايكروسوفت.");
            A("app-groove", "مشغّل الموسيقى (Groove)", "بيشغّل موسيقى اشتريتها من مايكروسوفت.");
            A("app-mail", "البريد والتقويم", "تطبيق البريد المدمج.");
            A("app-onenote", "OneNote (نسخة المتجر)", "OneNote من المتجر. نسخة Office منفصلة.");
            A("app-recorder", "مسجل الصوت", "بيسجل صوت من المايك.");
            A("app-alarms", "المنبّه والساعة", "مؤقتات ومنبهات وساعة عالمية.");
            A("app-camera", "الكاميرا", "تطبيق الكاميرا، لكاميرا الويب.");
            A("app-sticky", "Sticky Notes", "ملاحظات لاصقة على سطح المكتب.");
            A("app-clipchamp", "Clipchamp", "محرر فيديو، في الإصدارات اللي بتيجي بيه.");

            // ------------------------------------------------ performance
            A("visual-effects",
                "أنيميشن أقل، ونفس وضوح الخط",
                "أنيميشن الشبابيك والقوايم وشريط المهام، والتلاشي في القوايم.",
                "القوايم والشبابيك بتظهر على طول بدل ما تتحرك. الخط بيفضل ناعم والصور المصغّرة بتفضل، وهما الحاجتين اللي إعداد «best performance» بيرميهم.",
                "اعمل Sign out وادخل تاني علشان تظهر في كل حاجة.");

            A("transparency",
                "من غير شفافية في الشبابيك",
                "تأثير الشفافية في Start وشريط المهام.",
                "شغل أقل شوية لكارت الشاشة. الشكل بيبقى مسطّح.");

            A("power-plan",
                "خطة الطاقة High performance",
                "بتخلي المعالج على سرعته الكاملة بدل ما يهدّى وهو فاضي.",
                "على جهاز مكتبي ده بيزوّد الحرارة والكهربا أكتر من أي مكسب. مش بيخلّي قرص بطيء أو ٤ جيجا رام أسرع، علشان كده مقفول.",
                "",
                "مش بيرجع أوتوماتيك: اختار Balanced من Power Options.");

            A("hibernate",
                "إيقاف الـ Hibernation",
                "ملف الـ Hibernation و Fast Startup.",
                "بيوفّر حوالي ١.٥ جيجا من القرص (٤٠٪ من الرام). كمان بيقفل Fast Startup، وده بيبطّئ الإقلاع من هارد ديسك. علشان كده مقفول.",
                "",
                "مش بيرجع أوتوماتيك: شغّل powercfg /hibernate on من Command Prompt أدمن.");

            // ------------------------------------------------ cleanup
            A("cleanup-temp",
                "مسح الملفات المؤقتة الأقدم من ٧ أيام",
                "ملفات زيادة في فولدر Temp بتاعك وفي Windows\\Temp.",
                "بيوفّر مساحة. الملفات الأحدث من أسبوع مش بتتمس، والملفات المستخدمة بتتخطى.",
                "",
                "الملفات الممسوحة بتضيع. علشان كده فيه شرط الـ٧ أيام.");

            A("cleanup-do",
                "تفريغ كاش تنزيل التحديثات",
                "كاش Delivery Optimization: أجزاء التحديثات اللي ويندوز بيحتفظ بيها للمشاركة مع أجهزة تانية.",
                "بيوفّر مساحة. التحديثات الجاية هتنزّل تاني من مايكروسوفت.",
                "",
                "مفيش رجوع: الكاش بيتملى لوحده.");

            A("cleanup-componentstore",
                "تنظيف ملفات التحديثات القديمة (DISM)",
                "بيشيل النسخ القديمة من مكونات ويندوز من WinSxS.",
                "ممكن يوفّر ١-٣ جيجا. بياخد ١٥-٤٠ دقيقة على هارد ديسك، وبعدها التحديثات القديمة اللي اتشالت مش هينفع تتشال. ويندوز بيفضل قابل للتحديث.",
                "",
                "مش بيرجع. ويندوز بيفضل شغال وبيتحدث.");

            // ------------------------------------------------ kept
            Kept("Windows Update", "Windows Update",
                "سايبينه شغال. قفله بيوقف تحديثات الأمان وبيبوّظ آلية الصيانة اللي ويندوز بيصلّح بيها نفسه.");
            Kept("Microsoft Defender", "Microsoft Defender",
                "سايبينه شغال. ده الانتي فيروس الوحيد هنا، وشيله بيوفّر رام قليلة مقارنة باللي بتخسره.");
            Kept("Edge and WebView2", "Edge و WebView2",
                "سايبينهم. WebView2 هو المحرك اللي Madify وبرامج تانية بترسم بيه شباكها، وشيله بيكسّرها.");
            Kept("WinSxS component store", "مخزن مكونات WinSxS",
                "سايبينه. ويندوز بيصلّح نفسه ويتحدث منه. شيله بيخلي الجهاز مش قابل للتصليح.");
            Kept("Drivers and device power settings", "التعريفات وإعدادات طاقة الأجهزة",
                "مش بنلمسها. مفاتيح «اقفل الجهاز ده لتوفير الطاقة» بتعمل مشاكل أكتر من اللي بتوفّره على الهاردوير ده.");
            Kept("Xbox services and Game Bar", "خدمات Xbox و Game Bar",
                "مش بنلمسها، لأنك بتلعب على الجهاز. قفلها من تغييرات Atlas اللي بتكلفك ميزات في الألعاب.");
            Kept("Page file", "ملف الترحيل (Page file)",
                "مش بنلمسه. مع ٤ جيجا رام هو اللي بيمنع البرامج من إنها تتقفل لما الرام تخلص.");
            Kept("System Restore", "System Restore",
                "مش بنلمسه. البرنامج بيعمل بيه نقطة استعادة قبل أي تغيير.");
            Kept("SysMain (Superfetch)", "SysMain (Superfetch)",
                "سايبينه شغال. على هارد ديسك هو اللي بيخلي البرامج تفتح أسرع. على SSD كان يستحق القفل.");
            Kept("Microsoft Store and winget", "Microsoft Store و winget",
                "سايبينهم. هما الطريقة اللي التطبيقات المشالة بترجع بيها، واللي بتسطّب بيها حاجات جديدة.");
            Kept("Windows activation and licences", "التنشيط والتراخيص",
                "مش بنلمسها. البرنامج مش بيغيّر ترخيص ولا مفتاح ولا نسخة.");
        }

        public static void Apply(List<Tweak> items)
        {
            foreach (Tweak t in items)
            {
                if (t.Kind == Kind.Info)
                {
                    string[] k;
                    if (K.TryGetValue(t.Title, out k))
                    {
                        t.Title = k[0];
                        t.What = k[1];
                    }
                    continue;
                }

                string[] v;
                if (!T.TryGetValue(t.Id, out v)) continue;

                t.Title = v[0];
                if (!string.IsNullOrEmpty(v[1])) t.What = v[1];

                if (!string.IsNullOrEmpty(v[2])) t.Effect = v[2];
                else if (t.Kind == Kind.Appx) t.Effect = t.DefaultOn ? S.AppEffect : S.AppEffectKeep;

                if (!string.IsNullOrEmpty(v[3])) t.Note = v[3];

                if (!string.IsNullOrEmpty(v[4])) t.UndoNote = v[4];
                else if (t.Kind == Kind.Appx) t.UndoNote = S.AppUndo;
                else if (t.Kind == Kind.Svc) t.UndoNote = S.SvcUndo;
                else if (t.Kind == Kind.Reg) t.UndoNote = S.RegUndo;
                else if (t.Kind == Kind.Task) t.UndoNote = S.TaskUndo;
            }
        }

        /// <summary>Ids the catalog has that Arabic does not cover yet. Used by the build check.</summary>
        public static List<string> Missing(IEnumerable<Tweak> items)
        {
            List<string> missing = new List<string>();
            foreach (Tweak t in items)
            {
                if (t.Kind == Kind.Info)
                {
                    if (!K.ContainsKey(t.Title)) missing.Add("kept:" + t.Title);
                }
                else if (!T.ContainsKey(t.Id)) missing.Add(t.Id);
            }
            return missing;
        }
    }
}
