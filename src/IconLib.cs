using System;
using System.Collections.Generic;
using System.IO;

// 기본 아이콘 라이브러리 (Segoe Fluent Icons 글리프) + 앱 → 아이콘 자동 매칭
namespace PineDock
{
    class LibIcon { public string Key, Name, Cat; public int Code, Hue; }
    class Match { public string Key; public int Hue; public Match(string k, int h) { Key = k; Hue = h; } }

    static class IconLib
    {
        public static readonly string[] Cats = { "전체", "시스템", "웹", "문서", "개발", "소통", "미디어", "그래픽", "게임", "생활" };
        public static readonly List<LibIcon> All = new List<LibIcon>();
        static readonly Dictionary<string, LibIcon> ByKey = new Dictionary<string, LibIcon>();
        static void A(string cat, string key, int code, int hue, string name) { LibIcon i = new LibIcon { Cat = cat, Key = key, Code = code, Hue = hue, Name = name }; All.Add(i); ByKey[key] = i; }

        static IconLib()
        {
            // 시스템
            A("시스템", "explorer", 0xED25, 42, "파일 탐색기"); A("시스템", "folder", 0xE8B7, 40, "폴더"); A("시스템", "pc", 0xE7F4, 210, "내 PC");
            A("시스템", "trash", 0xE74D, 215, "휴지통"); A("시스템", "settings", 0xE713, 222, "설정"); A("시스템", "control", 0xE9E9, 200, "제어판");
            A("시스템", "taskmgr", 0xE9D9, 150, "작업 관리자"); A("시스템", "terminal", 0xE756, 255, "터미널"); A("시스템", "download", 0xE896, 200, "다운로드");
            A("시스템", "documents", 0xE8A5, 215, "문서"); A("시스템", "desktop", 0xECA5, 190, "바탕화면 보기"); A("시스템", "lock", 0xE72E, 230, "잠금");
            A("시스템", "power", 0xE7E8, 0, "전원"); A("시스템", "search", 0xE721, 210, "검색"); A("시스템", "store", 0xE719, 205, "스토어");
            A("시스템", "cloud", 0xE753, 205, "클라우드"); A("시스템", "archive", 0xE7B8, 32, "압축"); A("시스템", "capture", 0xE924, 330, "캡처");
            A("시스템", "printer", 0xE749, 210, "프린터"); A("시스템", "wifi", 0xE701, 205, "네트워크"); A("시스템", "bluetooth", 0xE702, 215, "블루투스");
            A("시스템", "shield", 0xEA18, 145, "보안"); A("시스템", "tools", 0xE90F, 25, "도구"); A("시스템", "remote", 0xE703, 210, "원격 연결");
            A("시스템", "usb", 0xECF0, 210, "USB"); A("시스템", "apps", 0xE71D, 220, "앱"); A("시스템", "keyboard", 0xE765, 220, "키보드");
            // 웹
            A("웹", "browser", 0xE774, 205, "웹 브라우저"); A("웹", "world", 0xE909, 190, "세계"); A("웹", "share", 0xE72D, 200, "공유");
            A("웹", "link", 0xE71B, 210, "링크");
            A("웹", "news", 0xE7BC, 20, "뉴스");
            // 문서
            A("문서", "notepad", 0xE70B, 200, "메모장"); A("문서", "word", 0xE8D2, 215, "워드"); A("문서", "sheet", 0xE80A, 140, "스프레드시트");
            A("문서", "slides", 0xEB05, 15, "프레젠테이션"); A("문서", "pdf", 0xEA90, 0, "PDF"); A("문서", "hwp", 0xE88B, 200, "한글");
            A("문서", "calendar", 0xE787, 355, "캘린더"); A("문서", "mail", 0xE715, 205, "메일"); A("문서", "book", 0xE736, 28, "책");
            A("문서", "todo", 0xE9D5, 210, "할 일"); A("문서", "calc", 0xE8EF, 25, "계산기"); A("문서", "clipboard", 0xE77F, 35, "클립보드");
            A("문서", "edit", 0xE70F, 260, "편집"); A("문서", "translate", 0xE8C1, 195, "번역"); A("문서", "chart", 0xE9D2, 150, "차트");
            // 개발
            A("개발", "code", 0xE943, 205, "코드 편집기"); A("개발", "git", 0xED5D, 15, "Git"); A("개발", "database", 0xEE94, 30, "데이터베이스");
            A("개발", "bug", 0xEBE8, 100, "디버그"); A("개발", "ai", 0xE99A, 265, "AI"); A("개발", "sparkle", 0xE794, 285, "반짝");
            A("개발", "chip", 0xEEA1, 180, "하드웨어"); A("개발", "server", 0xE968, 215, "서버");
            // 소통
            A("소통", "chat", 0xE8BD, 50, "메신저"); A("소통", "chats", 0xE8F2, 235, "채팅방"); A("소통", "video-call", 0xE714, 210, "화상 회의");
            A("소통", "people", 0xE716, 245, "사람들"); A("소통", "phone", 0xE717, 140, "전화"); A("소통", "headset", 0xE95B, 240, "헤드셋");
            A("소통", "contact", 0xE77B, 200, "연락처"); A("소통", "megaphone", 0xE789, 15, "공지");
            // 미디어
            A("미디어", "music", 0xE8D6, 340, "음악"); A("미디어", "video", 0xE8AA, 0, "동영상"); A("미디어", "play", 0xE768, 0, "플레이어");
            A("미디어", "photo", 0xE91B, 300, "사진"); A("미디어", "camera", 0xE722, 210, "카메라"); A("미디어", "mic", 0xE720, 0, "녹음");
            A("미디어", "record", 0xEE51, 0, "녹화"); A("미디어", "headphones", 0xE7F6, 280, "헤드폰"); A("미디어", "volume", 0xE767, 200, "볼륨");
            // 그래픽
            A("그래픽", "paint", 0xE790, 30, "그림판"); A("그래픽", "brush", 0xE771, 320, "브러시"); A("그래픽", "pen", 0xEDFB, 265, "펜");
            A("그래픽", "crop", 0xE7A8, 180, "자르기"); A("그래픽", "picture", 0xE8B9, 160, "그림");
            A("그래픽", "sign", 0xEE56, 200, "서명");
            // 게임
            A("게임", "game", 0xE7FC, 140, "게임"); A("게임", "puzzle", 0xEA86, 285, "퍼즐"); A("게임", "star", 0xE734, 45, "즐겨찾기");
            A("게임", "fire", 0xECAD, 15, "인기");
            // 생활
            A("생활", "clock", 0xE823, 220, "시계"); A("생활", "timer", 0xE916, 15, "타이머"); A("생활", "weather", 0xE706, 45, "날씨");
            A("생활", "map", 0xE707, 125, "지도"); A("생활", "home", 0xE80F, 28, "홈"); A("생활", "heart", 0xEB51, 350, "하트");
            A("생활", "bulb", 0xEA80, 50, "아이디어"); A("생활", "shop", 0xE7BF, 20, "쇼핑"); A("생활", "bank", 0xE825, 210, "은행");
            A("생활", "plane", 0xE709, 200, "여행"); A("생활", "car", 0xE804, 0, "자동차"); A("생활", "study", 0xE7BE, 260, "공부");
            A("생활", "work", 0xE821, 30, "업무"); A("생활", "coffee", 0xEC32, 25, "카페"); A("생활", "food", 0xED56, 15, "음식");
            A("생활", "key", 0xE8D7, 45, "암호"); A("생활", "moon", 0xEC46, 250, "야간"); A("생활", "flag", 0xE7C1, 0, "깃발");
        }

        public static LibIcon Get(string key) { LibIcon i; return key != null && ByKey.TryGetValue(key, out i) ? i : null; }

        // ── 앱 매칭: 실행 파일 이름 / 표시 이름의 토큰 → 아이콘 + 고유 색 ──
        class Rule { public string[] T; public string Key; public int Hue; }
        static readonly List<Rule> Rules = new List<Rule>();
        static void R(string key, int hue, params string[] toks) { Rules.Add(new Rule { Key = key, Hue = hue, T = toks }); }
        static bool rulesReady;
        static void BuildRules()
        {
            if (rulesReady) return; rulesReady = true;
            R("explorer", 42, "explorer", "파일 탐색기", "file explorer");
            R("world", 195, "msedge", "edge"); R("browser", 8, "chrome", "크롬"); R("fire", 25, "firefox"); R("browser", 152, "whale", "웨일");
            R("browser", 355, "opera"); R("browser", 18, "brave"); R("browser", 210, "iexplore"); R("browser", 265, "arc"); R("browser", 200, "vivaldi");
            R("chat", 50, "kakaotalk", "카카오톡"); R("chat", 140, "line"); R("chat", 200, "telegram"); R("chat", 140, "whatsapp");
            R("chats", 235, "discord", "디스코드"); R("chats", 310, "slack"); R("people", 245, "teams", "ms-teams"); R("video-call", 215, "zoom", "줌");
            R("video-call", 200, "webex"); R("mail", 205, "outlook", "olk", "thunderbird", "mailspring", "메일"); R("calendar", 355, "calendar", "캘린더", "outlookcal");
            R("code", 205, "code", "vscode", "visual studio code"); R("code", 275, "devenv", "visual studio"); R("code", 18, "sublime_text", "sublime");
            R("code", 100, "notepad++"); R("code", 250, "cursor"); R("code", 130, "idea64", "intellij", "pycharm64", "pycharm", "webstorm64", "rider64", "clion64", "android studio", "studio64");
            R("git", 15, "git", "github", "sourcetree", "fork", "gitkraken"); R("terminal", 255, "cmd", "powershell", "pwsh", "wt", "windowsterminal", "터미널", "명령 프롬프트", "git-bash", "putty", "mobaxterm");
            R("database", 30, "ssms", "dbeaver", "heidisql", "mysqlworkbench", "datagrip64", "sqldeveloper"); R("server", 210, "docker", "docker desktop", "vmware", "virtualbox", "hyper-v");
            R("ai", 22, "claude"); R("ai", 160, "chatgpt"); R("ai", 205, "copilot"); R("sparkle", 220, "gemini");
            R("notepad", 200, "notepad", "메모장"); R("edit", 260, "onenote", "notion", "obsidian", "evernote", "typora", "memo", "메모"); R("todo", 210, "todo", "ticktick", "할 일");
            R("word", 215, "winword", "word", "워드"); R("sheet", 140, "excel", "엑셀", "scalc"); R("slides", 15, "powerpnt", "powerpoint", "파워포인트", "keynote");
            R("pdf", 0, "acrobat", "acrord32", "pdf", "foxit", "sumatrapdf", "ezpdf"); R("hwp", 200, "hwp", "hword", "한글", "한컴");
            R("calc", 25, "calc", "calculator", "calculatorapp", "계산기"); R("paint", 30, "mspaint", "paint", "그림판"); R("translate", 150, "papago", "파파고"); R("translate", 210, "deepl", "translator");
            R("brush", 210, "photoshop", "포토샵"); R("pen", 30, "illustrator", "일러스트"); R("pen", 270, "figma"); R("brush", 140, "clipstudiopaint", "clip studio"); R("brush", 330, "krita"); R("brush", 40, "gimp");
            R("picture", 220, "lightroom"); R("video", 265, "premiere", "afterfx", "after effects", "davinci", "resolve", "vegas", "vrew", "capcut", "filmora");
            R("music", 140, "spotify"); R("music", 145, "melon", "멜론"); R("music", 210, "genie", "지니", "flo", "vibe", "bugs", "벅스"); R("music", 345, "itunes", "applemusic", "apple music");
            R("music", 25, "foobar2000", "aimp", "winamp", "musicbee"); R("play", 0, "youtube", "유튜브"); R("video", 45, "potplayer", "potplayermini64", "팟플레이어");
            R("video", 25, "vlc"); R("video", 210, "kmplayer", "mpc-hc64", "mpc-be64", "gom", "곰플레이어", "media player", "wmplayer"); R("play", 0, "netflix", "넷플릭스");
            R("photo", 300, "photos", "사진", "honeyview", "꿀뷰", "irfanview", "xnview", "imageglass", "nomacs"); R("camera", 210, "camera", "windowscamera", "카메라");
            R("record", 0, "obs64", "obs", "bandicam", "반디캠"); R("mic", 0, "soundrecorder", "녹음기", "audacity"); R("capture", 330, "snippingtool", "screensketch", "sharex", "캡처", "picpick", "lightshot");
            R("game", 210, "steam", "스팀"); R("game", 220, "epicgameslauncher", "epic games"); R("game", 205, "battle.net", "배틀넷"); R("game", 0, "riotclientservices", "riot", "leagueclient", "league of legends", "valorant");
            R("game", 120, "xbox", "gamebar"); R("game", 45, "nexon", "넥슨", "maplestory", "메이플"); R("game", 280, "minecraft", "마인크래프트"); R("game", 15, "ea", "origin", "eadesktop"); R("game", 220, "ubisoft", "uplay");
            R("archive", 32, "bandizip", "반디집", "7zfm", "7-zip", "winrar", "alzip", "알집", "peazip"); R("cloud", 205, "onedrive", "원드라이브"); R("cloud", 210, "dropbox"); R("cloud", 45, "googledrivefs", "google drive", "구글 드라이브"); R("cloud", 145, "naver mybox", "mybox");
            R("taskmgr", 150, "taskmgr", "작업 관리자", "procexp", "process explorer"); R("control", 200, "control", "제어판"); R("settings", 222, "systemsettings", "ms-settings", "설정");
            R("store", 205, "winstore", "microsoft store", "스토어"); R("remote", 210, "mstsc", "anydesk", "teamviewer", "원격", "rustdesk", "parsec"); R("key", 45, "keepass", "bitwarden", "1password", "비밀번호");
            R("shield", 145, "msmpeng", "defender", "v3", "alyac", "알약", "malwarebytes"); R("shop", 20, "coupang", "쿠팡"); R("bank", 210, "bank", "은행", "toss", "토스");
            R("chart", 150, "hts", "kiwoom", "키움", "영웅문", "tradingview"); R("map", 125, "maps", "지도", "naver map"); R("weather", 45, "weather", "날씨"); R("clock", 220, "alarms", "clock", "시계", "알람");
            R("printer", 210, "printer", "프린터"); R("search", 30, "everything", "listary", "search", "검색"); R("tools", 25, "powertoys", "ccleaner", "geek", "revo", "hwinfo64", "cpu-z", "crystaldiskinfo");
            R("bluetooth", 215, "bluetooth"); R("wifi", 205, "network", "네트워크"); R("keyboard", 220, "autohotkey", "keyboard"); R("headphones", 280, "voicemeeter", "eartrumpet");
        }

        static string Norm(string s) { return (s ?? "").Trim().ToLowerInvariant(); }
        // 글자·숫자가 아닌 것은 모두 띄어쓰기로 (단어 단위로 비교하려고)
        static string Words(string s) { char[] c = s.ToCharArray(); for (int i = 0; i < c.Length; i++) if (!char.IsLetterOrDigit(c[i]) && c[i] != '+') c[i] = ' '; return string.Join(" ", new string(c).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)); }

        // 항목에 맞는 라이브러리 아이콘 (없으면 null → 원래 아이콘의 실루엣으로 만든다)
        public static Match Find(Item it)
        {
            BuildRules();
            if (it.Kind == "trash") return new Match("trash", 215);
            if (it.Kind == "desktop") return new Match("desktop", 190);
            if (it.Kind == "folder") return FolderMatch(it.Path);
            string exe = Norm(Path.GetFileNameWithoutExtension(it.ExePath ?? it.Path)), lnk = Norm(Path.GetFileNameWithoutExtension(it.Path)), label = Norm(it.Label);
            if (it.Kind == "uri") { string u = Norm(it.Path); if (u.StartsWith("ms-settings")) return new Match("settings", 222); if (u.StartsWith("http")) return new Match("browser", 205); if (u.StartsWith("mailto")) return new Match("mail", 205); }
            // 1) 실행 파일 이름이 토큰과 정확히 같을 때  2) 바로가기·표시 이름에 토큰이 들어 있을 때(4글자 이상 또는 한글)
            foreach (Rule r in Rules) foreach (string t in r.T) if (exe == t || lnk == t) return new Match(r.Key, r.Hue);
            string words = " " + Words(label) + " " + Words(lnk) + " ";
            foreach (Rule r in Rules) foreach (string t in r.T)
            {
                bool hangul = t[0] >= 0xAC00;
                if (hangul ? (label.Contains(t) || lnk.Contains(t)) : (words.Contains(" " + t + " ") || (t.Length >= 5 && exe.StartsWith(t)))) return new Match(r.Key, r.Hue);
            }
            if (it.Kind == "file") return ExtMatch(Path.GetExtension(it.Path));
            return null;
        }
        static Match FolderMatch(string path)
        {
            string up = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), n = Norm(Path.GetFileName((path ?? "").TrimEnd('\\')));
            if (string.Equals((path ?? "").TrimEnd('\\'), Path.Combine(up, "Downloads"), StringComparison.OrdinalIgnoreCase) || n == "downloads" || n == "다운로드") return new Match("download", 200);
            if (n == "documents" || n == "문서") return new Match("documents", 215);
            if (n == "pictures" || n == "사진" || n == "그림") return new Match("photo", 300);
            if (n == "music" || n == "음악") return new Match("music", 340);
            if (n == "videos" || n == "동영상") return new Match("video", 0);
            if (n == "desktop" || n == "바탕 화면" || n == "바탕화면") return new Match("pc", 210);
            if (n.Contains("onedrive") || n.Contains("dropbox") || n.Contains("drive")) return new Match("cloud", 205);
            if (n.Contains("game") || n.Contains("게임")) return new Match("game", 140);
            if (n.Contains("code") || n.Contains("coding") || n.Contains("project") || n.Contains("dev") || n.Contains("코딩")) return new Match("code", 205);
            return new Match("folder", 40);
        }
        static Match ExtMatch(string ext)
        {
            switch (Norm(ext))
            {
                case ".pdf": return new Match("pdf", 0);
                case ".doc": case ".docx": case ".rtf": case ".odt": return new Match("word", 215);
                case ".xls": case ".xlsx": case ".csv": case ".ods": return new Match("sheet", 140);
                case ".ppt": case ".pptx": case ".key": return new Match("slides", 15);
                case ".hwp": case ".hwpx": return new Match("hwp", 200);
                case ".txt": case ".md": case ".log": return new Match("notepad", 200);
                case ".png": case ".jpg": case ".jpeg": case ".gif": case ".webp": case ".bmp": case ".heic": return new Match("photo", 300);
                case ".mp3": case ".flac": case ".wav": case ".m4a": case ".ogg": return new Match("music", 340);
                case ".mp4": case ".mkv": case ".avi": case ".mov": case ".webm": return new Match("video", 0);
                case ".zip": case ".7z": case ".rar": case ".alz": case ".egg": return new Match("archive", 32);
                case ".url": case ".html": case ".htm": return new Match("browser", 205);
                case ".py": case ".js": case ".ts": case ".cs": case ".java": case ".cpp": case ".c": case ".json": case ".ps1": case ".sh": return new Match("code", 205);
                case ".psd": return new Match("brush", 210);
                case ".ics": return new Match("calendar", 355);
            }
            return null;
        }
    }
}
