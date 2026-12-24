import { isMacedonian } from "../i18n";

// The cities come from the database with their Latin names. The backend has the same list for its
// messages and for the search (RideVasil.Services/Localization/MacedonianTexts.cs).
const MACEDONIAN = {
  "Skopje": "Скопје",
  "Bitola": "Битола",
  "Ohrid": "Охрид",
  "Strumica": "Струмица",
  "Tetovo": "Тетово",
  "Kumanovo": "Куманово",
  "Prilep": "Прилеп",
  "Štip": "Штип",
  "Veles": "Велес",
  "Gostivar": "Гостивар",
  "Struga": "Струга",
  "Kičevo": "Кичево",
  "Kavadarci": "Кавадарци",
  "Negotino": "Неготино",
  "Kočani": "Кочани",
  "Radoviš": "Радовиш",
  "Gevgelija": "Гевгелија",
  "Debar": "Дебар",
  "Kriva Palanka": "Крива Паланка",
  "Delčevo": "Делчево",
  "Berovo": "Берово",
  "Vinica": "Виница",
  "Sveti Nikole": "Свети Николе",
  "Probištip": "Пробиштип",
  "Kratovo": "Кратово",
  "Krusevo": "Крушево",
  "Resen": "Ресен",
  "Bogdanci": "Богданци",
  "Valandovo": "Валандово",
  "Demir Kapija": "Демир Капија",
  "Demir Hisar": "Демир Хисар",
  "Makedonski Brod": "Македонски Брод",
  "Pehčevo": "Пехчево",
  "Rosoman": "Росоман"
};

// a city's name in the chosen language
export const cityLabel = (name) => (isMacedonian() && MACEDONIAN[name]) || name;
