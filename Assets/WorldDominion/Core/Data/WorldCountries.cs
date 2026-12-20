using System;
using System.Collections.Generic;
using System.Globalization;
using WorldDominion.Core.Model;

namespace WorldDominion.Core.Data
{
    /// <summary>
    /// Dünya ölkələri: ISO kodu | ad | region | əhali (mln, təxmini) | inkişaf (0-100) | açıqlıq (0-100).
    /// Göstəricilər oyun balansı üçün təxmini qiymətlərdir.
    /// </summary>
    public static class WorldCountries
    {
        const string Raw = @"
AF|Əfqanıstan|Asiya|42|12|5
AL|Albaniya|Avropa|2.8|55|60
DZ|Əlcəzair|Afrika|46|45|30
AD|Andorra|Avropa|0.08|85|90
AO|Anqola|Afrika|37|30|30
AG|Antiqua və Barbuda|Şimali Amerika|0.1|60|80
AR|Argentina|Cənubi Amerika|46|62|75
AM|Ermənistan|Asiya|2.8|52|55
AU|Avstraliya|Okeaniya|27|90|92
AT|Avstriya|Avropa|9.1|88|88
AZ|Azərbaycan|Asiya|10.2|58|35
BS|Baham adaları|Şimali Amerika|0.4|70|85
BH|Bəhreyn|Yaxın Şərq|1.6|70|15
BD|Banqladeş|Asiya|173|32|40
BB|Barbados|Şimali Amerika|0.3|68|88
BY|Belarus|Avropa|9.2|55|10
BE|Belçika|Avropa|11.8|87|88
BZ|Beliz|Şimali Amerika|0.4|45|75
BJ|Benin|Afrika|14|22|45
BT|Butan|Asiya|0.8|40|55
BO|Boliviya|Cənubi Amerika|12.4|40|60
BA|Bosniya və Herseqovina|Avropa|3.2|52|55
BW|Botsvana|Afrika|2.7|48|75
BR|Braziliya|Cənubi Amerika|216|58|70
BN|Bruney|Asiya|0.45|72|20
BG|Bolqarıstan|Avropa|6.4|65|72
BF|Burkina-Faso|Afrika|23|15|15
BI|Burundi|Afrika|13|10|20
CV|Kabo-Verde|Afrika|0.6|45|80
KH|Kamboca|Asiya|17|30|20
CM|Kamerun|Afrika|28|25|25
CA|Kanada|Şimali Amerika|40|92|93
CF|Mərkəzi Afrika Respublikası|Afrika|5.7|8|20
TD|Çad|Afrika|18|10|15
CL|Çili|Cənubi Amerika|19.6|70|85
CN|Çin|Asiya|1410|68|10
CO|Kolumbiya|Cənubi Amerika|52|52|68
KM|Komor adaları|Afrika|0.85|25|45
CG|Konqo Respublikası|Afrika|6|28|25
CD|Konqo Demokratik Respublikası|Afrika|102|10|20
CR|Kosta-Rika|Şimali Amerika|5.2|62|90
CI|Kot-d'İvuar|Afrika|29|28|45
HR|Xorvatiya|Avropa|3.9|75|82
CU|Kuba|Şimali Amerika|11|45|10
CY|Kipr|Avropa|1.3|80|85
CZ|Çexiya|Avropa|10.9|82|88
DK|Danimarka|Avropa|5.9|94|96
DJ|Cibuti|Afrika|1.1|30|25
DM|Dominika|Şimali Amerika|0.07|50|85
DO|Dominikan Respublikası|Şimali Amerika|11.3|50|68
EC|Ekvador|Cənubi Amerika|18|48|62
EG|Misir|Yaxın Şərq|112|42|20
SV|Salvador|Şimali Amerika|6.3|42|45
GQ|Ekvatorial Qvineya|Afrika|1.7|35|10
ER|Eritreya|Afrika|3.7|10|5
EE|Estoniya|Avropa|1.4|84|92
SZ|Esvatini|Afrika|1.2|30|15
ET|Efiopiya|Afrika|126|18|25
FJ|Fici|Okeaniya|0.93|48|60
FI|Finlandiya|Avropa|5.6|92|96
FR|Fransa|Avropa|68|88|85
GA|Qabon|Afrika|2.4|42|25
GM|Qambiya|Afrika|2.8|20|50
GE|Gürcüstan|Asiya|3.7|55|55
DE|Almaniya|Avropa|84|91|90
GH|Qana|Afrika|34|35|70
GR|Yunanıstan|Avropa|10.4|78|82
GD|Qrenada|Şimali Amerika|0.13|58|85
GT|Qvatemala|Şimali Amerika|18|40|50
GN|Qvineya|Afrika|14|15|15
GW|Qvineya-Bisau|Afrika|2.1|12|35
GY|Qayana|Cənubi Amerika|0.8|50|65
HT|Haiti|Şimali Amerika|11.7|12|20
HN|Honduras|Şimali Amerika|10.6|35|45
HU|Macarıstan|Avropa|9.6|76|62
IS|İslandiya|Avropa|0.39|92|95
IN|Hindistan|Asiya|1430|45|65
ID|İndoneziya|Asiya|278|52|62
IR|İran|Yaxın Şərq|89|50|15
IQ|İraq|Yaxın Şərq|45|38|35
IE|İrlandiya|Avropa|5.3|93|94
IL|İsrail|Yaxın Şərq|9.8|86|72
IT|İtaliya|Avropa|59|84|85
JM|Yamayka|Şimali Amerika|2.8|50|75
JP|Yaponiya|Asiya|124|90|88
JO|İordaniya|Yaxın Şərq|11.3|48|30
KZ|Qazaxıstan|Asiya|20|60|25
KE|Keniya|Afrika|55|30|50
KI|Kiribati|Okeaniya|0.13|30|80
KP|Şimali Koreya|Asiya|26|15|2
KR|Cənubi Koreya|Asiya|51.7|88|82
XK|Kosovo|Avropa|1.6|45|65
KW|Küveyt|Yaxın Şərq|4.3|75|35
KG|Qırğızıstan|Asiya|7|35|35
LA|Laos|Asiya|7.6|30|10
LV|Latviya|Avropa|1.9|78|88
LB|Livan|Yaxın Şərq|5.4|40|45
LS|Lesoto|Afrika|2.3|22|60
LR|Liberiya|Afrika|5.4|12|55
LY|Liviya|Afrika|6.9|30|15
LI|Lixtenşteyn|Avropa|0.04|95|90
LT|Litva|Avropa|2.8|80|88
LU|Lüksemburq|Avropa|0.66|95|94
MG|Madaqaskar|Afrika|30|12|45
MW|Malavi|Afrika|21|12|55
MY|Malayziya|Asiya|34|70|55
MV|Maldiv adaları|Asiya|0.52|55|45
ML|Mali|Afrika|23|12|15
MT|Malta|Avropa|0.53|85|85
MH|Marşall adaları|Okeaniya|0.04|35|85
MR|Mavritaniya|Afrika|4.9|25|30
MU|Mavriki|Afrika|1.3|65|80
MX|Meksika|Şimali Amerika|129|60|58
FM|Mikroneziya|Okeaniya|0.11|35|85
MD|Moldova|Avropa|2.5|48|65
MC|Monako|Avropa|0.04|95|70
MN|Monqolustan|Asiya|3.4|48|70
ME|Monteneqro|Avropa|0.62|62|65
MA|Mərakeş|Afrika|37|45|35
MZ|Mozambik|Afrika|33|12|35
MM|Myanma|Asiya|54|25|5
NA|Namibiya|Afrika|2.6|42|75
NR|Nauru|Okeaniya|0.01|45|80
NP|Nepal|Asiya|30|28|58
NL|Niderland|Avropa|17.9|92|93
NZ|Yeni Zelandiya|Okeaniya|5.2|90|96
NI|Nikaraqua|Şimali Amerika|7|35|10
NE|Niger|Afrika|27|8|10
NG|Nigeriya|Afrika|224|30|45
MK|Şimali Makedoniya|Avropa|1.8|58|65
NO|Norveç|Avropa|5.5|96|97
OM|Oman|Yaxın Şərq|4.6|68|20
PK|Pakistan|Asiya|240|30|35
PW|Palau|Okeaniya|0.02|60|88
PS|Fələstin|Yaxın Şərq|5.4|25|20
PA|Panama|Şimali Amerika|4.4|65|75
PG|Papua-Yeni Qvineya|Okeaniya|10.3|22|50
PY|Paraqvay|Cənubi Amerika|6.9|48|60
PE|Peru|Cənubi Amerika|34|52|58
PH|Filippin|Asiya|117|45|55
PL|Polşa|Avropa|37|78|80
PT|Portuqaliya|Avropa|10.4|82|90
QA|Qətər|Yaxın Şərq|2.7|85|20
RO|Rumıniya|Avropa|19|70|72
RU|Rusiya|Avropa|144|62|12
RW|Ruanda|Afrika|14|25|20
KN|Sent-Kits və Nevis|Şimali Amerika|0.05|65|85
LC|Sent-Lusiya|Şimali Amerika|0.18|55|85
VC|Sent-Vinsent və Qrenadinlər|Şimali Amerika|0.1|52|85
WS|Samoa|Okeaniya|0.22|45|75
SM|San-Marino|Avropa|0.03|88|90
ST|San-Tome və Prinsipi|Afrika|0.23|30|75
SA|Səudiyyə Ərəbistanı|Yaxın Şərq|36|75|5
SN|Seneqal|Afrika|18|25|60
RS|Serbiya|Avropa|6.6|62|55
SC|Seyşel adaları|Afrika|0.1|68|75
SL|Syerra-Leone|Afrika|8.8|12|50
SG|Sinqapur|Asiya|5.9|95|45
SK|Slovakiya|Avropa|5.4|78|80
SI|Sloveniya|Avropa|2.1|85|88
SB|Solomon adaları|Okeaniya|0.74|25|65
SO|Somali|Afrika|18|5|10
ZA|Cənubi Afrika|Afrika|62|52|75
SS|Cənubi Sudan|Afrika|11|5|5
ES|İspaniya|Avropa|48|85|88
LK|Şri-Lanka|Asiya|22|48|55
SD|Sudan|Afrika|48|12|5
SR|Surinam|Cənubi Amerika|0.62|45|70
SE|İsveç|Avropa|10.5|93|95
CH|İsveçrə|Avropa|8.8|96|95
SY|Suriya|Yaxın Şərq|23|15|5
TW|Tayvan|Asiya|23.4|88|88
TJ|Tacikistan|Asiya|10|25|10
TZ|Tanzaniya|Afrika|67|22|40
TH|Tailand|Asiya|71|62|35
TL|Şərqi Timor|Asiya|1.4|28|70
TG|Toqo|Afrika|9|20|30
TO|Tonqa|Okeaniya|0.1|45|65
TT|Trinidad və Tobaqo|Şimali Amerika|1.5|65|78
TN|Tunis|Afrika|12.4|48|40
TR|Türkiyə|Asiya|85|65|35
TM|Türkmənistan|Asiya|6.5|40|3
TV|Tuvalu|Okeaniya|0.01|35|85
UG|Uqanda|Afrika|48|18|30
UA|Ukrayna|Avropa|37|50|55
AE|Birləşmiş Ərəb Əmirlikləri|Yaxın Şərq|9.5|88|15
GB|Birləşmiş Krallıq|Avropa|68|90|90
US|Amerika Birləşmiş Ştatları|Şimali Amerika|335|92|82
UY|Uruqvay|Cənubi Amerika|3.4|70|92
UZ|Özbəkistan|Asiya|36|42|15
VU|Vanuatu|Okeaniya|0.33|30|75
VA|Vatikan|Avropa|0.001|80|10
VE|Venesuela|Cənubi Amerika|28|30|10
VN|Vyetnam|Asiya|99|52|10
YE|Yəmən|Yaxın Şərq|34|8|5
ZM|Zambiya|Afrika|20.5|25|55
ZW|Zimbabve|Afrika|16.7|22|25
";

        static List<CountryDefinition> _all;

        public static IReadOnlyList<CountryDefinition> All
        {
            get
            {
                if (_all == null) _all = Parse();
                return _all;
            }
        }

        public static CountryDefinition Find(string code)
        {
            var all = All;
            for (int i = 0; i < all.Count; i++) if (all[i].Code == code) return all[i];
            return null;
        }

        static List<CountryDefinition> Parse()
        {
            var list = new List<CountryDefinition>();
            var lines = Raw.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                var p = line.Trim().Split('|');
                if (p.Length != 6) continue;
                list.Add(new CountryDefinition
                {
                    Code = p[0],
                    Name = p[1],
                    Region = p[2],
                    PopulationMillions = float.Parse(p[3], CultureInfo.InvariantCulture),
                    Development = int.Parse(p[4], CultureInfo.InvariantCulture),
                    Democracy = int.Parse(p[5], CultureInfo.InvariantCulture)
                });
            }
            list.Sort((a, b) => AzCompare(a.Name, b.Name));
            return list;
        }

        const string Alphabet = "AaBbCcÇçDdEeƏəFfGgĞğHhXxIıİiJjKkQqLlMmNnOoÖöPpRrSsŞşTtUuÜüVvYyZzWw";

        static int Order(char c)
        {
            int i = Alphabet.IndexOf(c);
            if (i < 0) return 1000 + c;
            return i / 2;
        }

        /// <summary>Azərbaycan əlifbası sırası ilə müqayisə (mədəniyyət məlumatından asılı deyil).</summary>
        public static int AzCompare(string a, string b)
        {
            int n = Math.Min(a.Length, b.Length);
            for (int i = 0; i < n; i++)
            {
                int d = Order(a[i]) - Order(b[i]);
                if (d != 0) return d;
            }
            return a.Length - b.Length;
        }
    }
}
