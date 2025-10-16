import os
import numpy as np
import faiss
import pandas as pd
from openai import OpenAI

# === Конфигурация ===
API_KEY = "sk-VDqn6JmLxPaSWp5Tgw_76Q"
BASE_URL = "https://llm.t1v.scibox.tech/v1"
FAQ_FILE = "smart_support_vtb_belarus_faq_final.xlsx"

FAISS_INDEX_FILE = "vector_store.index"
METADATA_FILE = "metadata.pkl"

# Инициализация клиента SciBox 
client = OpenAI(api_key=API_KEY, base_url=BASE_URL)

# Глобальные переменные
_index = None
_metadata_df = None


def _get_embeddings(texts):
    """Получает эмбеддинги через SciBox bge-m3."""
    texts = [str(t) if pd.notna(t) else "" for t in texts]
    response = client.embeddings.create(model="bge-m3", input=texts)
    return np.array([item.embedding for item in response.data], dtype=np.float32)


def init_vector_store(force_rebuild=False):
    """Инициализирует FAISS-индекс из Excel-файла."""
    global _index, _metadata_df

    if not force_rebuild and os.path.exists(FAISS_INDEX_FILE) and os.path.exists(METADATA_FILE):
        _index = faiss.read_index(FAISS_INDEX_FILE)
        _metadata_df = pd.read_pickle(METADATA_FILE)
        print(f"✅ Загружено {_index.ntotal} документов из кэша.")
        return

    if not os.path.exists(FAQ_FILE):
        raise FileNotFoundError(f"Файл {FAQ_FILE} не найден! Поместите его в корень проекта.")

    df = pd.read_excel(FAQ_FILE)
    required_cols = ["Основная категория", "Подкатегория", "Шаблонный ответ"]
    for col in required_cols:
        if col not in df.columns:
            raise ValueError(f"В Excel отсутствует колонка: {col}")

    df = df.dropna(subset=["Шаблонный ответ"]).reset_index(drop=True)
    contents = df["Шаблонный ответ"].tolist()

    print(f"🧠 Векторизация {len(contents)} шаблонных ответов...")
    embeddings = _get_embeddings(contents)

    dim = embeddings.shape[1]
    _index = faiss.IndexFlatIP(dim)
    faiss.normalize_L2(embeddings)
    _index.add(embeddings)

    faiss.write_index(_index, FAISS_INDEX_FILE)
    _metadata_df = df
    _metadata_df.to_pickle(METADATA_FILE)
    print(f"💾 Индекс сохранён в {FAISS_INDEX_FILE}")


def _generate_refined_answer(user_message: str, retrieved_answer: str) -> str:
    prompt = f"""
    Ты — опытный оператор службы поддержки банка ВТБ (Беларусь).
    На основе официального шаблона из внутренней базы знаний сформулируй **естественный, вежливый и клиентоориентированный ответ**.

    Официальный шаблон:
    «{retrieved_answer}»

    Запрос клиента:
    «{user_message}»

    Требования:
    - Ответ должен быть написан от первого лица («Здравствуйте!», «Рекомендуем...», «Вы можете...»).
    - Можно переформулировать шаблон, чтобы он звучал естественно в контексте запроса клиента.
    - НЕЛЬЗЯ добавлять информацию, которой нет в официальном шаблоне.
 
    Ответ должен быть готов к отправке клиенту без дополнительной правки.
    """
    try:
        response = client.chat.completions.create(
            model="Qwen2.5-72B-Instruct-AWQ",
            messages=[{"role": "user", "content": prompt}],
            temperature=0.3,
            max_tokens=400
        )
        return response.choices[0].message.content.strip()
    except Exception as e:
        print(f"⚠️ Ошибка генерации через Qwen2.5: {e}")
        # Fallback - простой ответ на основе шаблона
        return f"Здравствуйте! {retrieved_answer}" if retrieved_answer else "Извините, не удалось обработать ваш запрос. Пожалуйста, обратитесь к оператору."


def process_support_query(user_message: str):
    global _index, _metadata_df
    
    if _index is None or _metadata_df is None:
        raise RuntimeError("Векторный индекс не инициализирован.")

    try:
        # Векторизация и поиск (ищем 5 лучших результатов из базы)
        query_emb = _get_embeddings([user_message])
        faiss.normalize_L2(query_emb)
        D, I = _index.search(query_emb, 5)  # Ищем 5 лучших результата из базы
        
        # Собираем результаты с проверкой границ
        db_results = []
        for i in range(len(I[0])):
            idx = I[0][i]
            score = D[0][i]
            
            # Проверяем что индекс в пределах данных
            if idx < len(_metadata_df) and idx >= 0:
                row = _metadata_df.iloc[idx]
                
                # Проверяем что все необходимые колонки существуют
                if (pd.notna(row.get("Основная категория")) and 
                    pd.notna(row.get("Подкатегория")) and 
                    pd.notna(row.get("Шаблонный ответ"))):
                    
                    db_results.append({
                        "category": str(row["Основная категория"]),
                        "subcategory": str(row["Подкатегория"]),
                        "suggestion_db": str(row["Шаблонный ответ"]),
                        "source_row": int(idx),
                        "similarity": float(score)
                    })

        if not db_results:
            # Ничего не найдено - генерируем ответ с нуля
            llm_answer = _generate_refined_answer(user_message, "")
            return {
                "category": "Общие вопросы",
                "subcategory": "Техническая поддержка",
                "suggestion_db": None,
                "suggestion_llm": llm_answer,
                "source_row": -1,
                "similarity": 0.0,
                "mode": "generated_only",
                "score": 0.0,
                "top_results": [],
                "llm_variants": []  # Добавляем пустой список для нейронных вариантов
            }

        # Берем лучший результат
        best_result = db_results[0]
        top_score = best_result["similarity"]

        # Генерируем 2 дополнительных варианта от нейронки на основе лучших результатов из базы
        llm_variants = []
        successful_variants = 0

        # Берем топ-2 результата из базы для генерации нейронных вариантов
        for i in range(min(2, len(db_results))):
            try:
                db_answer = db_results[i]["suggestion_db"]
                llm_variant = _generate_refined_answer(user_message, db_answer)
                llm_variants.append({
                    "content": llm_variant,
                    "based_on_db_index": i,
                    "similarity": db_results[i]["similarity"]
                })
                successful_variants += 1
                print(f"✅ Сгенерирован нейронный вариант {successful_variants} на основе ответа из базы #{i+1}")
            except Exception as e:
                print(f"⚠️ Ошибка генерации нейронного варианта на основе базы #{i+1}: {e}")
                # Продолжаем генерировать остальные варианты, даже если один упал

        print(f"🎯 Успешно сгенерировано нейронных вариантов: {successful_variants} из {min(2, len(db_results))}")

        # Определяем режим работы на основе лучшего результата
        if top_score >= 0.7:
            # Высокая релевантность - используем шаблонный ответ
            result = {
                "category": best_result["category"],
                "subcategory": best_result["subcategory"],
                "suggestion_db": best_result["suggestion_db"],
                "suggestion_llm": None,
                "source_row": best_result["source_row"],
                "similarity": top_score,
                "mode": "db_only",
                "score": top_score,
                "top_results": db_results[:3],  # 3 результата из базы
                "llm_variants": llm_variants    # 🔴 ДОБАВЛЯЕМ НЕЙРОННЫЕ ВАРИАНТЫ
            }
        elif top_score >= 0.5:
            # Средняя релевантность - дорабатываем AI
            llm_answer = _generate_refined_answer(user_message, best_result["suggestion_db"])
            result = {
                "category": best_result["category"],
                "subcategory": best_result["subcategory"],
                "suggestion_db": best_result["suggestion_db"],
                "suggestion_llm": llm_answer,
                "source_row": best_result["source_row"],
                "similarity": top_score,
                "mode": "generated_db",
                "score": top_score,
                "top_results": db_results[:3],  # 3 результата из базы
                "llm_variants": llm_variants    # 🔴 ДОБАВЛЯЕМ НЕЙРОННЫЕ ВАРИАНТЫ
            }
        else:
            # Низкая релевантность - генерируем ответ
            llm_answer = _generate_refined_answer(user_message, best_result["suggestion_db"])
            result = {
                "category": best_result["category"],
                "subcategory": best_result["subcategory"],
                "suggestion_db": None,
                "suggestion_llm": llm_answer,
                "source_row": best_result["source_row"],
                "similarity": top_score,
                "mode": "generated_only",
                "score": top_score,
                "top_results": db_results[:3],  # 3 результата из базы
                "llm_variants": llm_variants    # 🔴 ДОБАВЛЯЕМ НЕЙРОННЫЕ ВАРИАНТЫ
            }
            
        # 🔴 ДОБАВЬТЕ ЭТО ДЛЯ ДЕБАГА:
        print(f"🔍 [DEBUG] Возвращаемый результат содержит llm_variants: {len(result['llm_variants'])}")
        print(f"🔍 [DEBUG] Полный результат: {result}")  # 🔴 ВАЖНО: выведем весь результат
        
        return result
            
    except Exception as e:
        print(f"❌ Критическая ошибка в process_support_query: {e}")
        # Возвращаем корректный ответ даже при ошибке
        return {
            "category": "Ошибка",
            "subcategory": "Системная",
            "suggestion_db": None,
            "suggestion_llm": f"Извините, произошла системная ошибка: {str(e)}",
            "source_row": -1,
            "similarity": 0.0,
            "mode": "error",
            "score": 0.0,
            "top_results": [],
            "llm_variants": []  # 🔴 ДОБАВЛЯЕМ ДАЖЕ В ОШИБКЕ
        }

# Автоинициализация при импорте
if os.path.exists(FAQ_FILE):
    init_vector_store()
else:
    print(f"⚠️  Предупреждение: {FAQ_FILE} не найден. Положите его в корень проект.")