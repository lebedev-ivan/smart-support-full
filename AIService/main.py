from fastapi import FastAPI, HTTPException
from pydantic import BaseModel
from typing import Optional
import logging


from ai_assistant import process_support_query, init_vector_store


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

class SupportResponse(BaseModel):
    category: str
    subcategory: str
    suggestion_db: Optional[str] = None
    suggestion_llm: Optional[str] = None
    source_row: int
    similarity: float
    mode: str  

class FeedbackRequest(BaseModel):
    user_message: str
    selected_answer: str  # "db", "llm", или текст
    is_helpful: bool
    save_to_kb: Optional[bool] = False

@app.post("/api/feedback")
async def feedback(request: FeedbackRequest):
    logger.info(f"Feedback: {request}")
    return {"status": "ok", "message": "Спасибо за обратную связь!"}

@app.on_event("startup")
async def startup_event():
    """Инициализация векторного индекса при запуске."""
    try:
        init_vector_store()
        logger.info("✅ Векторный индекс успешно загружен из Excel.")
    except Exception as e:
        logger.error(f"❌ Ошибка инициализации: {e}")
        raise

@app.post("/api/smart-support", response_model=SupportResponse)
async def smart_support(request: SupportRequest):
    """
    Принимает сообщение клиента и возвращает:
    - Основную категорию и подкатегорию из FAQ,
    - Точный шаблонный ответ (без изменений!),
    - Номер строки в Excel (для проверки).
    
    Если подходящий ответ не найден — возвращается заглушка.
    """
    user_msg = request.user_message.strip()
    if not user_msg:
        raise HTTPException(status_code=400, detail="Поле 'user_message' не может быть пустым.")

    try:
        result = process_support_query(user_msg)
        return SupportResponse(
            category=result["category"],
            subcategory=result["subcategory"],
            suggestion_db=result.get("suggestion_db"),
            suggestion_llm=result.get("suggestion_llm"),
            source_row=result["source_row"],
            similarity=float(result["similarity"]),
            mode=result["mode"],
            score=result["score"]
        )
    except Exception as e:
        logger.error(f"Ошибка обрабтки запроса: {e}")
        raise HTTPException(status_code=500, detail="Внутренняя ошибка ИИ-модуля. Попробуйте позже.")
