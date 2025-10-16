from fastapi import FastAPI, HTTPException
from pydantic import BaseModel
from typing import Optional
from typing import List
from datetime import datetime

import json
import logging
import os


from ai_assistant import process_support_query, init_vector_store

FEEDBACK_LOG = "feedback_log.jsonl"

logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)

app = FastAPI(
    title="Smart Support API — ВТБ (Беларусь)",
    description="""
    AI-ассистент для операторов службы поддержки.
    
    **Важно**: система **не генерирует текст**, а возвращает **точный шаблонный ответ** из официальной базы знаний (`smart_support_vtb_belarus_faq_final.xlsx`).
    
    Используется семантический поиск через эмбеддинги `bge-m3` (SciBox) + FAISS.
    """,
    version="1.0",
    contact={
        "name": "Команда хакатона",
    }
)

class SupportRequest(BaseModel):
    user_message: str

class DBResult(BaseModel):
    category: str
    subcategory: str
    suggestion_db: str
    source_row: int
    similarity: float

class LLMVariant(BaseModel):
    content: str
    based_on_db_index: int
    similarity: float

class SupportResponse(BaseModel):
    category: str
    subcategory: str
    suggestion_db: Optional[str] = None
    suggestion_llm: Optional[str] = None
    source_row: int
    similarity: float
    mode: str  
    score: float
    top_results: List[DBResult] = []
    llm_variants: List[LLMVariant] = []  # 🔴 ДОБАВЬ ЭТУ СТРОЧКУ!

class FeedbackRequest(BaseModel):
    user_message: str
    selected_answer: str  # "db", "llm", или текст
    answer_text: str
    is_helpful: bool
    source_row: Optional[int] = None
    similarity: float

@app.post("/api/feedback")
async def feedback(request: FeedbackRequest):
    # Подготавливаем запись
    log_entry = {
        "timestamp": datetime.utcnow().isoformat(),
        "user_message": request.user_message,
        "selected_answer": request.selected_answer,
        "answer_text": request.answer_text,
        "is_helpful": request.is_helpful,
        "source_row": request.source_row,
        "similarity": request.similarity
    }

    # Сохраняем в файл (для будущего дообучения)
    with open(FEEDBACK_LOG, "a", encoding="utf-8") as f:
        f.write(json.dumps(log_entry, ensure_ascii=False) + "\n")

    logger.info(f"Feedback received: {request.is_helpful}, source_row={request.source_row}")

    return {
        "status": "ok",
        "message": "Обратная связь сохранена. Спасибо!"
    }

@app.on_event("startup")
async def startup_event():
    """Инициализация векторного индекса при запуске."""
    try:
        init_vector_store()
        logger.info("✅ Векторный индекс успешно загружен из Excel.")

        if not os.path.exists(FEEDBACK_LOG):
            with open(FEEDBACK_LOG, "w", encoding="utf-8") as f:
                pass

    except Exception as e:
        logger.error(f"❌ Ошибка инициализации: {e}")
        raise

@app.post("/api/smart-support", response_model=SupportResponse)
async def smart_support(request: SupportRequest):
    user_msg = request.user_message.strip()
    if not user_msg:
        raise HTTPException(status_code=400, detail="Поле 'user_message' не может быть пустым.")

    try:
        result = process_support_query(user_msg)
        
        # Формируем top_results из результатов AI
        top_results = []
        if "top_results" in result:
            for r in result["top_results"]:
                top_results.append(DBResult(
                    category=r["category"],
                    subcategory=r["subcategory"],
                    suggestion_db=r["suggestion_db"],
                    source_row=r["source_row"],
                    similarity=r["similarity"]
                ))
        
        # 🔴 ДОБАВЬ ЭТОТ БЛОК ДЛЯ llm_variants:
        llm_variants = []
        if "llm_variants" in result:
            for variant in result["llm_variants"]:
                llm_variants.append(LLMVariant(
                    content=variant["content"],
                    based_on_db_index=variant["based_on_db_index"],
                    similarity=variant["similarity"]
                ))
        
        return SupportResponse(
            category=result["category"],
            subcategory=result["subcategory"],
            suggestion_db=result.get("suggestion_db"),
            suggestion_llm=result.get("suggestion_llm"),
            source_row=result["source_row"],
            similarity=float(result["similarity"]),
            mode=result["mode"],
            score=result["score"],
            top_results=top_results,
            llm_variants=llm_variants  # 🔴 ДОБАВЬ ЭТО ПОЛЕ
        )
    except Exception as e:
        logger.error(f"Ошибка обрабтки запроса: {e}")
        raise HTTPException(status_code=500, detail="Внутренняя ошибка ИИ-модуля. Попробуйте позже.")