import os
import sys
import time
import threading

# Configurare UTF-8 pentru afisarea corecta a diacriticelor.
sys.stdout.reconfigure(
    encoding="utf-8",
    errors="replace"
)

sys.stderr.reconfigure(
    encoding="utf-8",
    errors="replace"
)

# Functionare exclusiv locala, fara acces la internet.
os.environ["HF_HUB_OFFLINE"] = "1"
os.environ["TRANSFORMERS_OFFLINE"] = "1"

import numpy as np

from fastapi import FastAPI
from pydantic import BaseModel
from sentence_transformers import SentenceTransformer, CrossEncoder

app = FastAPI(title="Librarie Online - AI Semantic Search")

print("Se incarca modelul semantic E5...", flush=True)

semantic_model = SentenceTransformer(
    "intfloat/multilingual-e5-small",
    local_files_only=True
)

print("Se incarca modelul BGE Reranker...", flush=True)

reranker = CrossEncoder(
    "BAAI/bge-reranker-v2-m3",
    max_length=512,
    local_files_only=True
)

print("Modelele AI au fost incarcate cu succes.", flush=True)

MAX_RESULTS = 5
MAX_CANDIDATES = 15

# Prag minim provizoriu de relevanta BGE.
MIN_BGE_SCORE = 0.05

# Cache pentru vectorii semantici ai cartilor.
embedding_cache = {}

# Protejam modelele si cache-ul impotriva accesului simultan.
search_lock = threading.Lock()


class SearchRequest(BaseModel):
    query: str
    books: list[dict]


def build_book_text(book):
    return (
        f"Titlu: {book.get('title', '')}. "
        f"Autor: {book.get('author', '')}. "
        f"Categorie: {book.get('category', '')}. "
        f"Descriere: {book.get('description', '')}"
    )


def get_book_embeddings(books, book_texts):

    missing_books = {}

    for book, text in zip(books, book_texts):

        book_id = book.get("bookId")

        cached = embedding_cache.get(book_id)

        if cached is None or cached["text"] != text:

            missing_books[book_id] = text

    # Calculam vectorii numai pentru cartile noi sau modificate.
    if missing_books:

        missing_ids = list(missing_books.keys())

        missing_texts = [
            "passage: " + missing_books[book_id]
            for book_id in missing_ids
        ]

        new_embeddings = semantic_model.encode(
            missing_texts,
            normalize_embeddings=True,
            show_progress_bar=False
        )

        for book_id, embedding in zip(
            missing_ids, new_embeddings
        ):
            embedding_cache[book_id] = {
                "text": missing_books[book_id],
                "embedding": embedding
            }

    # Recuperam vectorii in ordinea cartilor primite.
    embeddings = np.stack([
        embedding_cache[book.get("bookId")]["embedding"]
        for book in books
    ])

    print(
        f"E5 Cache: {len(books)} carti analizate, "
        f"{len(missing_books)} vectori calculati, "
        f"{len(books) - len(missing_books)} reutilizati.",
        flush=True
    )

    return embeddings


@app.get("/health")
def health():

    return {
        "status": "ok",
        "semanticModel": "multilingual-e5-small",
        "rerankerModel": "bge-reranker-v2-m3"
    }


@app.post("/search")
def semantic_search(request: SearchRequest):

    query = request.query.strip()

    if not query or not request.books:

        return {
            "results": [],
            "topScores": []
        }

    with search_lock:

        return perform_search(request, query)


def perform_search(request, query):

    total_start = time.perf_counter()

    print(
        f"Semantic AI: interogare primita = {query}",
        flush=True
    )

    # ETAPA 1: Cautare semantica E5.
    e5_start = time.perf_counter()

    query_embedding = semantic_model.encode(
        "query: " + query,
        normalize_embeddings=True,
        show_progress_bar=False
    )

    book_texts = [
        build_book_text(book)
        for book in request.books
    ]

    book_embeddings = get_book_embeddings(
        request.books,
        book_texts
    )

    semantic_scores = book_embeddings @ query_embedding

    candidates = []

    for book, text, score in zip(
        request.books,
        book_texts,
        semantic_scores
    ):

        candidates.append({
            "bookId": book.get("bookId"),
            "title": book.get("title", ""),
            "text": text,
            "semanticScore": float(score)
        })

    candidates.sort(
        key=lambda item: item["semanticScore"],
        reverse=True
    )

    candidates = candidates[:MAX_CANDIDATES]

    e5_duration = time.perf_counter() - e5_start

    print(
        f"E5 AI: timp total = {e5_duration:.2f} secunde",
        flush=True
    )

    # ETAPA 2: Rerangare BGE.
    bge_start = time.perf_counter()

    pairs = [
        (query, candidate["text"])
        for candidate in candidates
    ]

    rerank_scores = reranker.predict(
        pairs,
        show_progress_bar=False
    )

    results = []

    for candidate, score in zip(
        candidates,
        rerank_scores
    ):

        results.append({
            "bookId": candidate["bookId"],
            "score": float(score),
            "semanticScore": candidate["semanticScore"]
        })

    results.sort(
        key=lambda item: item["score"],
        reverse=True
    )

    bge_duration = time.perf_counter() - bge_start

    print(
        f"BGE AI: timp total = {bge_duration:.2f} secunde",
        flush=True
    )

    print(
        f"BGE AI: candidati analizati = {len(candidates)}",
        flush=True
    )

    # ETAPA 3: Filtrare dupa relevanta minima.

    relevant_results = [
        result
        for result in results
        if result["score"] >= MIN_BGE_SCORE
    ]

    # Recomandam maximum 5 carti relevante.
    selected_results = relevant_results[:MAX_RESULTS]

    # Pastram scorurile nefiltrate pentru diagnostic.
    top_scores = results[:10]

    selected_ids = {
        result["bookId"]
        for result in selected_results
    }

    titles_by_id = {
        candidate["bookId"]: candidate["title"]
        for candidate in candidates
    }

    # ETAPA 4: Diagnostic in Output.

    print(
        "========== DIAGNOSTIC RELEVANTA AI ==========",
        flush=True
    )

    print(
        f"Interogare: {query}",
        flush=True
    )

    print(
        f"Prag minim BGE: {MIN_BGE_SCORE:.6f}",
        flush=True
    )

    for position, result in enumerate(results, start=1):

        title = titles_by_id.get(
            result["bookId"], "Titlu necunoscut"
        )

        if result["score"] < MIN_BGE_SCORE:

            status = "ELIMINATA - RELEVANTA INSUFICIENTA"

        elif result["bookId"] in selected_ids:

            status = "RECOMANDATA"

        else:

            status = "RELEVANTA - LIMITA DE REZULTATE"

        print(
            f"{position}. {title} | "
            f"E5 = {result['semanticScore']:.6f} | "
            f"BGE = {result['score']:.6f} | "
            f"{status}",
            flush=True
        )

    print(
        f"Carti relevante: {len(relevant_results)}",
        flush=True
    )

    print(
        f"Carti recomandate: {len(selected_results)}",
        flush=True
    )

    print(
        f"Carti eliminate: "
        f"{len(results) - len(relevant_results)}",
        flush=True
    )

    print(
        "============================================",
        flush=True
    )

    total_duration = time.perf_counter() - total_start

    print(
        f"Semantic AI: timp total = {total_duration:.2f} secunde",
        flush=True
    )

    return {
        "results": selected_results,
        "topScores": top_scores
    }