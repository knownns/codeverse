using System;
using WorldDominion.Core.Simulation;

namespace WorldDominion.Core.Data
{
    /// <summary>Ölkənin mədəni qrupuna uyğun ad və soyad generatoru.</summary>
    public static class NameGenerator
    {
        enum Pool { Turkic, Slavic, Western, Hispanic, Arabic, Chinese, Japanese, Korean, SouthAsian, African, Anglo, Persian, Caucasian }

        static readonly string[][] First =
        {
            new[] { "Elçin", "Rəşad", "Kamran", "Fuad", "Vüqar", "Elnur", "Tural", "Nicat", "Orxan", "Səməd", "Ramil", "Zaur", "Aynur", "Leyla", "Günel", "Nərmin", "İlham", "Mehman", "Ruslan", "Anar" },
            new[] { "Aleksandr", "Dmitri", "Sergey", "Andrey", "Viktor", "Oleq", "Mixail", "İqor", "Pavel", "Yuri", "Nikolay", "Yelena", "Olqa", "Natalya", "İrina", "Bohdan", "Taras", "Milan", "Dragan", "Stefan" },
            new[] { "Pierre", "Jean", "Lukas", "Maximilian", "Jan", "Pieter", "Marco", "Luca", "Henrik", "Lars", "Anders", "Sophie", "Claire", "Anna", "Elena", "Matteo", "Klaus", "Erik", "Mateusz", "Tomas" },
            new[] { "Carlos", "Juan", "Luis", "Miguel", "Alejandro", "Diego", "Javier", "Fernando", "Ricardo", "Andrés", "Pedro", "Lucía", "María", "Valentina", "Camila", "Gabriela", "Rafael", "Joaquín", "Mateo", "Sebastián" },
            new[] { "Əhməd", "Məhəmməd", "Xalid", "Ömər", "Yusif", "Həsən", "Hüseyn", "Səid", "Fəhd", "Abdullah", "Tariq", "Faisal", "Nadir", "Fatimə", "Leyla", "Amina", "Kərim", "Salim", "Rəşid", "Mustafa" },
            new[] { "Wei", "Jun", "Hao", "Lei", "Ming", "Qiang", "Tao", "Yong", "Jian", "Bo", "Xin", "Li", "Mei", "Fang", "Hui", "Chen", "Zhen", "Guang", "Peng", "Rui" },
            new[] { "Hiroshi", "Takashi", "Kenji", "Satoshi", "Makoto", "Daisuke", "Haruto", "Yuto", "Kazuki", "Shinji", "Yuki", "Akiko", "Naomi", "Emi", "Ryo", "Takumi", "Kenta", "Sho", "Masato", "Tetsuya" },
            new[] { "Min-jun", "Seo-jun", "Ji-ho", "Hyun-woo", "Sung-min", "Dong-hyun", "Jae-won", "Tae-yang", "Young-ho", "Jin-woo", "Ji-yeon", "Soo-ah", "Eun-ji", "Hye-jin", "Kyung-soo", "Sang-hoon", "Joon-ho", "Woo-jin", "Hyun-soo", "Min-ho" },
            new[] { "Rajesh", "Amit", "Vikram", "Sanjay", "Arjun", "Rahul", "Anil", "Suresh", "Imran", "Asif", "Farhan", "Priya", "Anjali", "Sunita", "Deepak", "Manoj", "Ravi", "Karan", "Nadeem", "Zubair" },
            new[] { "Kwame", "Kofi", "Chinedu", "Oluwaseun", "Tendai", "Juma", "Baraka", "Moussa", "Amadou", "Ibrahim", "Sipho", "Thabo", "Abebe", "Fatou", "Aisha", "Ngozi", "Emeka", "Yaw", "Kagiso", "Mamadou" },
            new[] { "James", "John", "Robert", "Michael", "William", "David", "Richard", "Thomas", "Daniel", "Matthew", "Andrew", "Sarah", "Emily", "Jessica", "Elizabeth", "Mark", "Paul", "Steven", "Brian", "Kevin" },
            new[] { "Əli", "Rza", "Məhdi", "Hüseyn", "Cavad", "Mehdi", "Reza", "Dariuş", "Kaveh", "Babək", "Siyavuş", "Firuz", "Nəsrin", "Mərziyə", "Şirin", "Pərviz", "Behruz", "Hamid", "Kərim", "Saman" },
            new[] { "Giorgi", "Levan", "David", "Nika", "Irakli", "Zurab", "Tamaz", "Armen", "Aram", "Tigran", "Davit", "Nino", "Mariam", "Ani", "Gor", "Vahan", "Lasha", "Sandro", "Ashot", "Hayk" }
        };

        static readonly string[][] Last =
        {
            new[] { "Məmmədov", "Əliyev", "Həsənov", "Hüseynov", "Quliyev", "İsmayılov", "Rzayev", "Babayev", "Kərimov", "Abbasov", "Nəsirov", "Səfərov", "Orucov", "Cəfərov", "Yılmaz", "Kaya", "Demir", "Nurlanov", "Toktarov", "Rahimov" },
            new[] { "İvanov", "Petrov", "Smirnov", "Kuznetsov", "Popov", "Sokolov", "Volkov", "Morozov", "Novikov", "Kovalenko", "Şevçenko", "Bondarenko", "Petrović", "Jovanović", "Nikolić", "Dimitrov", "Georgiev", "Lebedev", "Orlov", "Zaxarov" },
            new[] { "Dubois", "Martin", "Müller", "Schmidt", "Weber", "de Vries", "Jansen", "Rossi", "Bianchi", "Ricci", "Andersson", "Johansson", "Nielsen", "Kowalski", "Nowak", "Novák", "Bernard", "Fischer", "Lindqvist", "Moretti" },
            new[] { "García", "Rodríguez", "Martínez", "López", "González", "Pérez", "Sánchez", "Ramírez", "Torres", "Flores", "Rivera", "Gómez", "Díaz", "Cruz", "Morales", "Ortiz", "Silva", "Santos", "Oliveira", "Castro" },
            new[] { "əl-Həşimi", "əl-Mansur", "əl-Rəşid", "əl-Fərid", "əl-Qasım", "Haddad", "Nasser", "Khalil", "Saleh", "Abbas", "əl-Əmin", "Yasin", "Mansour", "Darwish", "əl-Zahir", "Hamdan", "Aziz", "Bakr", "Sabri", "Jabir" },
            new[] { "Wang", "Li", "Zhang", "Liu", "Chen", "Yang", "Huang", "Zhao", "Wu", "Zhou", "Xu", "Sun", "Ma", "Zhu", "Hu", "Guo", "He", "Lin", "Gao", "Luo" },
            new[] { "Satō", "Suzuki", "Takahashi", "Tanaka", "Watanabe", "Itō", "Yamamoto", "Nakamura", "Kobayashi", "Katō", "Yoshida", "Yamada", "Sasaki", "Yamaguchi", "Matsumoto", "Inoue", "Kimura", "Hayashi", "Shimizu", "Mori" },
            new[] { "Kim", "Lee", "Park", "Choi", "Jung", "Kang", "Cho", "Yoon", "Jang", "Lim", "Han", "Oh", "Seo", "Shin", "Kwon", "Hwang", "Ahn", "Song", "Yoo", "Hong" },
            new[] { "Sharma", "Verma", "Gupta", "Singh", "Kumar", "Patel", "Reddy", "Nair", "Iyer", "Khan", "Qureshi", "Chaudhry", "Malik", "Rahman", "Hossain", "Das", "Bose", "Mehta", "Joshi", "Rao" },
            new[] { "Mensah", "Okafor", "Adeyemi", "Mwangi", "Otieno", "Diallo", "Traoré", "Keita", "Ndlovu", "Dlamini", "Banda", "Phiri", "Tesfaye", "Kamara", "Sesay", "Nkosi", "Mutasa", "Abubakar", "Ouédraogo", "Koné" },
            new[] { "Smith", "Johnson", "Williams", "Brown", "Jones", "Miller", "Davis", "Wilson", "Anderson", "Taylor", "Thomas", "Moore", "Clark", "Lewis", "Walker", "Hall", "Young", "King", "Wright", "Scott" },
            new[] { "Hosseini", "Mohammadi", "Rezaei", "Ahmadi", "Karimi", "Moradi", "Jafari", "Rahimi", "Sadeghi", "Tehrani", "Shirazi", "Kazemi", "Ebrahimi", "Mousavi", "Ghorbani", "Najafi", "Bagheri", "Amini", "Heidari", "Sharifi" },
            new[] { "Beridze", "Kapanadze", "Gelashvili", "Lomidze", "Maisuradze", "Tsiklauri", "Javakhishvili", "Abashidze", "Petrosyan", "Hakobyan", "Sargsyan", "Grigoryan", "Harutyunyan", "Avetisyan", "Mkrtchyan", "Kvaratskhelia", "Chkheidze", "Gogia", "Vardanyan", "Khachatryan" }
        };

        static Pool PoolFor(string code, string region)
        {
            switch (code)
            {
                case "AZ": case "TR": case "KZ": case "UZ": case "KG": case "TM": return Pool.Turkic;
                case "RU": case "UA": case "BY": case "RS": case "BG": case "MK": case "ME": case "BA": case "HR": case "SI": case "MD": return Pool.Slavic;
                case "CN": case "TW": case "SG": return Pool.Chinese;
                case "JP": return Pool.Japanese;
                case "KR": case "KP": return Pool.Korean;
                case "IN": case "PK": case "BD": case "NP": case "LK": case "BT": case "MV": return Pool.SouthAsian;
                case "IR": case "TJ": case "AF": return Pool.Persian;
                case "GE": case "AM": return Pool.Caucasian;
                case "US": case "GB": case "CA": case "AU": case "NZ": case "IE": case "JM": case "BS": case "BB": case "TT": return Pool.Anglo;
                case "ES": case "PT": case "PH": return Pool.Hispanic;
                case "DZ": case "MA": case "TN": case "LY": case "EG": case "SD": case "MR": case "SO": case "DJ": case "KM": return Pool.Arabic;
            }
            switch (region)
            {
                case "Yaxın Şərq": return Pool.Arabic;
                case "Cənubi Amerika": return Pool.Hispanic;
                case "Şimali Amerika": return Pool.Hispanic;
                case "Afrika": return Pool.African;
                case "Avropa": return Pool.Western;
                case "Okeaniya": return Pool.Anglo;
                case "Asiya": return Pool.Chinese;
            }
            return Pool.Western;
        }

        public static void Generate(Rng rng, string countryCode, string region, out string first, out string last)
        {
            int p = (int)PoolFor(countryCode, region);
            first = rng.Pick(First[p]);
            last = rng.Pick(Last[p]);
        }

        public static string LeaderName(Rng rng, string countryCode, string region)
        {
            string f, l;
            Generate(rng, countryCode, region, out f, out l);
            return f + " " + l;
        }
    }
}
