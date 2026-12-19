
# Intelligent Online Bookstore – E-Commerce

An intelligent web-based e-commerce application developed using ASP.NET Core MVC, C#, Entity Framework Core, SQL Server, Python, and artificial intelligence technologies.

The application combines traditional online bookstore functionality with personalized book recommendations, semantic search, a conversational virtual assistant, and interactive voice accessibility.

The project integrates locally executed AI models and speech processing services to improve book discovery, personalization, and accessibility.

## Technologies

### Backend

- C#
- ASP.NET Core MVC
- Entity Framework Core
- ASP.NET Core Identity
- LINQ
- Dependency Injection
- Repository Pattern
- Service Layer
- ASP.NET Core Hosted Services
- REST APIs
- HTTP and JSON
- HttpClient

### Frontend

- HTML5
- CSS3
- JavaScript
- Razor Views
- Bootstrap
- jQuery
- AJAX
- Fetch API
- SVG
- HTML5 Audio API
- MediaRecorder API
- Web Audio API
- WAI-ARIA accessibility attributes
- Session Storage

### Database

- Microsoft SQL Server LocalDB
- Entity Framework Core migrations
- Relational database architecture

### Artificial Intelligence

- Python
- FastAPI
- Uvicorn
- Ollama
- Gemma 3 4B
- multilingual-e5-small
- BGE Reranker v2-m3
- Natural Language Processing (NLP)
- Semantic Search
- Text Embeddings
- Cosine Similarity
- Content-Based Filtering
- Semantic Reranking

### Speech Processing and Accessibility

- Piper Text-to-Speech (TTS)
- Romanian voice model: ro_RO-mihai-medium
- ONNX Runtime
- Faster-Whisper Speech-to-Text (STT)
- Whisper Small multilingual model
- CTranslate2
- Voice Activity Detection (VAD)
- Automatic silence detection
- Interactive voice guidance

### Development Tools

- Visual Studio
- Git
- GitHub

## Features

### Authentication and Authorization

- User registration and login
- Role-based authorization (Admin and User)
- User profile management
- Restricted administrator access
- User-specific shopping data

### Book Catalog and Administration

- Book management
- Author management
- Category management
- Publisher management
- Book descriptions and ISBN information
- Book cover upload, cropping, rotation, and replacement
- Advanced catalog filtering and sorting
- Book availability and stock management
- Book popularity calculation
- Average ratings and rating statistics
- Preorder support for unavailable books

### E-Commerce

- User-specific shopping cart
- Shopping cart quantity management
- Order placement and management
- Home delivery and easybox delivery options
- Cash on delivery and simulated card payment
- Promotional codes
- Automatic discount calculation
- Rule-based promotional offers
- Selection of the most advantageous eligible offer
- Order and preorder notifications
- Order history

### User Interaction

- User-specific favorites
- Book reviews
- Star-based rating system
- Rating requests for purchased books
- Personalized book recommendations
- User notifications

### AI-Powered Personalized Recommendations

The recommendation system analyzes user book ratings and identifies books with similar semantic characteristics.

- Content-based recommendation system
- Positive and negative rating analysis
- Semantic book representations
- Vector embeddings
- Cosine similarity calculation
- Personalized recommendation ranking
- Integration between ASP.NET Core and Python AI services

### AI-Powered Semantic Search

The semantic search system allows users to discover books using natural language instead of relying exclusively on exact keyword matching.

- Natural language queries
- Semantic understanding of book descriptions
- multilingual-e5-small embedding model
- Vector similarity calculation
- BGE Reranker v2-m3
- Semantic relevance ranking
- Natural language book discovery

### Conversational Virtual Assistant

The application integrates a local conversational AI assistant powered by Ollama and Gemma 3 4B.

- Natural language conversations
- Book discovery through conversational requests
- Interpretation of user literary preferences
- Budget-aware book suggestions
- Conversation history
- Integration with semantic search
- Voice input through Faster-Whisper
- Spoken responses through Piper TTS
- Replay of the latest assistant response

### Interactive Voice Accessibility

The application provides an optional voice accessibility mode available to authenticated users with the User role.

- Audio accessibility activation and deactivation
- Spoken descriptions of interface elements
- Mouse-hover voice feedback
- Keyboard-based audio navigation
- Spoken book titles, authors, categories, and descriptions
- Spoken prices and availability information
- Automatic reading of personalized recommendations
- Voice confirmation when adding books to favorites
- Voice confirmation when adding books to the shopping cart
- Spoken shopping cart totals
- Interactive directional guidance toward selected books
- Interactive directional guidance toward the checkout button
- Priority-based voice guidance without interruption from unrelated interface elements
- Spoken delivery and payment instructions
- Voice dictation of delivery addresses
- Spoken promotional offers and discount information
- Voice interaction with the virtual assistant
- Automatic recording termination after detected silence

### Local AI and Audio Processing

- Local execution of AI models
- Local text-to-speech processing
- Local speech-to-text processing
- Automatic management of Python services
- Automatic management of the Ollama service
- Automatic startup and shutdown of Piper and Whisper processes
- Communication through local HTTP endpoints
- No external cloud AI API required for the implemented local AI features

## System Architecture

The application follows a layered architecture based on ASP.NET Core MVC, with separate presentation, controller, business logic, data access, artificial intelligence, and speech processing components.

### Presentation Layer

The presentation layer contains Razor Views, HTML, CSS, Bootstrap, and JavaScript components.

Main interfaces:

- Home page
- Book catalog
- Book details
- Personalized recommendations
- Virtual assistant
- Favorites
- Shopping cart
- Checkout
- Order history
- Book ratings
- Notifications
- User profile
- Administration pages

### Controller Layer

The controller layer handles HTTP requests, authorization, application workflows, and communication with the service layer.

Main controllers:

- HomeController.cs
- BooksController.cs
- CatalogController.cs
- CosController.cs
- FavoritesController.cs
- ReviewsController.cs
- BookRatingsController.cs
- OrdersController.cs
- NotificationsController.cs
- DiscountsController.cs
- SemanticSearchController.cs
- AudioController.cs
- SpeechRecognitionController.cs

### Business Logic Layer

The service layer implements application-specific business logic.

Main services:

- BookService.cs
- OrderService.cs
- DiscountService.cs
- BookCoverService.cs
- BookRatingService.cs
- BookPopularityService.cs
- PersonalizedRecommendationService.cs
- SemanticSearchService.cs
- OllamaService.cs

### Data Access Layer

The data access layer manages database operations using Entity Framework Core and the Repository Pattern.

Main components:

- BookRepository.cs
- OrderRepository.cs
- ApplicationDbContext.cs
- Entity Framework Core
- SQL Server LocalDB

The database stores application entities, including books, authors, categories, publishers, users, favorites, reviews, ratings, orders, order items, discounts, and notifications.

## Artificial Intelligence Architecture

The AI subsystem consists of three main components:

1. Personalized recommendation engine
2. Semantic search engine
3. Conversational virtual assistant

### Personalized Recommendation Engine

Main components:

- HomeController.cs
- PersonalizedRecommendationService.cs
- BookRatingService.cs
- ApplicationDbContext.cs
- Python AI service
- multilingual-e5-small
- Cosine Similarity
- Content-Based Filtering

The recommendation service retrieves user ratings and book information. The AI component uses semantic representations of books to calculate similarities and identify personalized recommendations.

### Semantic Search Engine

Main components:

- SemanticSearchController.cs
- SemanticSearchService.cs
- Python AI service (main.py)
- FastAPI
- multilingual-e5-small
- BGE Reranker v2-m3

Processing workflow:

1. The user submits a natural language query.
2. SemanticSearchController processes the request.
3. SemanticSearchService communicates with the local Python AI service.
4. The embedding model generates semantic vector representations.
5. Cosine similarity identifies relevant book candidates.
6. The reranking model improves the relevance ordering.
7. Relevant books are returned to the ASP.NET Core application.
8. The results are displayed in the user interface.

### Conversational AI Assistant

Main components:

- SemanticSearchController.cs
- OllamaService.cs
- OllamaHostedService.cs
- SemanticSearchService.cs
- Gemma 3 4B
- virtual-friend.js

Ollama runs the Gemma 3 language model locally.

The virtual assistant interprets natural language requests, identifies literary preferences and budget constraints, and uses the semantic search subsystem to retrieve relevant books.

The assistant also integrates speech recognition and speech synthesis for voice-based interaction.

## Voice Accessibility Architecture

The voice accessibility subsystem integrates two independent local speech processing services:

- Piper TTS for speech synthesis
- Faster-Whisper STT for speech recognition

### Text-to-Speech Architecture

Main components:

- AudioController.cs
- PiperTTSHostedService.cs
- site.js
- tts_server.py
- FastAPI
- Piper TTS
- ONNX Runtime
- ro_RO-mihai-medium

Local service endpoint:

- http://127.0.0.1:8001
- POST /speak
- GET /health

Processing workflow:

1. The user interacts with an accessible interface element.
2. JavaScript identifies the corresponding text.
3. AudioController receives the speech synthesis request.
4. The controller sends the text to the local Piper service.
5. Piper generates Romanian speech using the Mihai voice model.
6. The generated WAV audio is returned to the browser.
7. The HTML5 Audio API plays the generated speech.

### Speech-to-Text Architecture

Main components:

- SpeechRecognitionController.cs
- WhisperSTTHostedService.cs
- virtual-friend.js
- checkout-audio.js
- stt_server.py
- FastAPI
- Faster-Whisper
- Whisper Small multilingual model
- CTranslate2

Local service endpoint:

- http://127.0.0.1:8002
- POST /transcribe
- GET /health

Processing workflow:

1. The user activates the microphone.
2. The browser records the user's voice using the MediaRecorder API.
3. The Web Audio API monitors voice activity.
4. Recording stops manually or after detected silence.
5. The recorded audio is sent to SpeechRecognitionController.
6. The controller forwards the recording to the local Whisper service.
7. Faster-Whisper converts Romanian speech into text.
8. The recognized text is returned to the application.
9. The user can submit the recognized text as a virtual assistant message or a delivery address.

### Interactive Audio Guidance

Main JavaScript components:

- site.js: central audio accessibility management
- catalog-guidance.js: directional guidance toward selected books
- cart-audio.js: shopping cart confirmation and checkout guidance
- checkout-audio.js: delivery, payment, and address accessibility
- checkout-promo-audio.js: spoken promotional offers and discounts
- virtual-friend.js: microphone recording and conversational voice interaction

The audio guidance system uses cursor coordinates and interface element positions to calculate directional instructions dynamically.

Priority-based audio management prevents unrelated interface elements from interrupting active guidance.

## Automatic Local Service Management

The ASP.NET Core application manages local AI and speech processing services using BackgroundService implementations registered in Program.cs.

| Hosted Service | Managed Component | Local Port |
|---|---|---|
| PythonAIHostedService.cs | Python AI service | 8000 |
| OllamaHostedService.cs | Ollama and Gemma 3 | 11434 |
| PiperTTSHostedService.cs | Piper TTS service | 8001 |
| WhisperSTTHostedService.cs | Faster-Whisper STT service | 8002 |

The hosted services manage local process execution and availability.

The Piper and Whisper hosted services use Windows Job Objects to support automatic process termination when the application stops.

The AI models and Python virtual environments are installed locally and are not bundled with the web application repository.

## Architecture Diagram

```mermaid
flowchart TD

    User["Authenticated User"]
    Admin["Administrator"]

    subgraph Frontend["Presentation Layer"]
        Razor["Razor Views / Bootstrap"]
        JS["JavaScript"]
        AudioJS["site.js"]
        CatalogJS["catalog-guidance.js"]
        CartJS["cart-audio.js"]
        CheckoutJS["checkout-audio.js"]
        PromoJS["checkout-promo-audio.js"]
        VirtualJS["virtual-friend.js"]
    end

    subgraph Backend["ASP.NET Core MVC"]
        Identity["ASP.NET Core Identity"]
        Home["HomeController"]
        Books["BooksController"]
        Catalog["CatalogController"]
        Cart["CosController"]
        Orders["OrdersController"]
        Favorites["FavoritesController"]
        Ratings["BookRatingsController"]
        Search["SemanticSearchController"]
        Audio["AudioController"]
        Speech["SpeechRecognitionController"]
    end

    subgraph Services["Business Logic Layer"]
        BookService["BookService"]
        OrderService["OrderService"]
        Discount["DiscountService"]
        Popularity["BookPopularityService"]
        RatingService["BookRatingService"]
        Recommendations["PersonalizedRecommendationService"]
        Semantic["SemanticSearchService"]
        OllamaService["OllamaService"]
    end

    subgraph AI["Artificial Intelligence"]
        PythonAI["Python FastAPI - Port 8000"]
        Embeddings["multilingual-e5-small"]
        Similarity["Cosine Similarity"]
        Reranker["BGE Reranker v2-m3"]
        Ollama["Ollama - Port 11434"]
        Gemma["Gemma 3 4B"]
    end

    subgraph Voice["Voice Accessibility"]
        Piper["Piper TTS - Port 8001"]
        Mihai["Romanian Mihai Voice Model"]
        Whisper["Faster-Whisper STT - Port 8002"]
        WhisperModel["Whisper Small Multilingual"]
    end

    subgraph Hosted["Automatic Service Management"]
        Program["Program.cs"]
        PythonHost["PythonAIHostedService"]
        OllamaHost["OllamaHostedService"]
        PiperHost["PiperTTSHostedService"]
        WhisperHost["WhisperSTTHostedService"]
    end

    subgraph Data["Data Access Layer"]
        BookRepository["BookRepository"]
        OrderRepository["OrderRepository"]
        Context["ApplicationDbContext"]
        Database[("SQL Server LocalDB")]
    end

    User --> Razor
    Admin --> Razor
    Razor --> Identity
    Razor --> JS

    Razor --> Home
    Razor --> Books
    Razor --> Catalog
    Razor --> Cart
    Razor --> Orders
    Razor --> Favorites
    Razor --> Ratings
    Razor --> Search

    JS --> AudioJS
    JS --> CatalogJS
    JS --> CartJS
    JS --> CheckoutJS
    JS --> PromoJS
    JS --> VirtualJS

    CatalogJS --> AudioJS
    CartJS --> AudioJS
    CheckoutJS --> AudioJS
    PromoJS --> AudioJS
    VirtualJS --> AudioJS

    AudioJS --> Audio
    VirtualJS --> Speech
    CheckoutJS --> Speech

    Audio --> Piper
    Piper --> Mihai

    Speech --> Whisper
    Whisper --> WhisperModel

    Home --> Recommendations
    Home --> RatingService

    Search --> Semantic
    Search --> OllamaService

    Recommendations --> PythonAI
    Recommendations --> Context

    Semantic --> PythonAI

    PythonAI --> Embeddings
    PythonAI --> Similarity
    PythonAI --> Reranker

    OllamaService --> Ollama
    Ollama --> Gemma

    Books --> BookService
    Catalog --> BookService
    Cart --> Discount
    Cart --> Context
    Orders --> OrderService
    Favorites --> Context
    Ratings --> RatingService

    RatingService --> Context
    Popularity --> Context
    Discount --> Context

    BookService --> BookRepository
    OrderService --> OrderRepository

    BookRepository --> Context
    OrderRepository --> Context

    Identity --> Context
    Context --> Database

    Program --> PythonHost
    Program --> OllamaHost
    Program --> PiperHost
    Program --> WhisperHost

    PythonHost -. manages .-> PythonAI
    OllamaHost -. manages .-> Ollama
    PiperHost -. manages .-> Piper
    WhisperHost -. manages .-> Whisper

    classDef ai fill:#fce4ec,stroke:#ad1457,color:#222
    classDef voice fill:#e8f5e9,stroke:#2e7d32,color:#222
    classDef backend fill:#e3f2fd,stroke:#1565c0,color:#222
    classDef database fill:#ede7f6,stroke:#512da8,color:#222
    classDef hosted fill:#fff3e0,stroke:#ef6c00,color:#222

    class PythonAI,Embeddings,Similarity,Reranker,Ollama,Gemma ai
    class Piper,Mihai,Whisper,WhisperModel,AudioJS,CatalogJS,CartJS,CheckoutJS,PromoJS,VirtualJS voice
    class Home,Books,Catalog,Cart,Orders,Favorites,Ratings,Search,Audio,Speech,Identity backend
    class BookRepository,OrderRepository,Context,Database database
    class Program,PythonHost,OllamaHost,PiperHost,WhisperHost hosted
```

## Security and Access Control

- ASP.NET Core Identity authentication
- Role-based authorization
- Restricted administrator functionality
- User-specific shopping carts and favorites
- Anti-forgery validation for protected requests
- Restricted access to speech processing endpoints
- Local AI and speech service communication
- Input validation and request size limits
- Local configuration of sensitive settings

## Screenshots

<img width="1916" height="851" alt="image" src="https://github.com/user-attachments/assets/ef82d411-de9d-461e-9d33-4b67b1002d5e" />
<img width="785" height="582" alt="image" src="https://github.com/user-attachments/assets/6db3ba85-7135-4613-92f4-1a816e2a2bad" />
<img width="822" height="425" alt="image" src="https://github.com/user-attachments/assets/8b92e219-8217-4beb-b520-fed569eba233" />
<img width="606" height="285" alt="image" src="https://github.com/user-attachments/assets/4741fffa-6f0b-42eb-9939-90cf77b10873" />

## Admin Pages

<img width="1912" height="877" alt="image" src="https://github.com/user-attachments/assets/0466cecf-629b-42a6-bce5-26a55c96f02d" />
<img width="1917" height="731" alt="image" src="https://github.com/user-attachments/assets/f87eb8cd-7fde-47fd-8691-b861dd2c8065" />
<img width="1917" height="852" alt="image" src="https://github.com/user-attachments/assets/218b5013-17cf-47b4-ad59-2f71fc1cf326" />
<img width="176" height="55" alt="image" src="https://github.com/user-attachments/assets/350ada5d-4da7-4a70-a3ed-59eccc58c2e2" />
<img width="1907" height="872" alt="image" src="https://github.com/user-attachments/assets/a305a4d6-ea44-411e-b699-7ced9feae90e" />
<img width="1917" height="770" alt="image" src="https://github.com/user-attachments/assets/a701aaa1-24e1-43da-80b4-530683b981ec" />
<img width="1897" height="855" alt="image" src="https://github.com/user-attachments/assets/37aa010d-dca7-40ff-9b81-8d9c86a09847" />
<img width="1917" height="731" alt="image" src="https://github.com/user-attachments/assets/d36b59a7-8aa5-4ab1-8f29-4d618b1e635d" />
<img width="197" height="97" alt="image" src="https://github.com/user-attachments/assets/cf92231b-a035-4c8f-8c36-5bb6251abe57" />
<img width="1917" height="667" alt="image" src="https://github.com/user-attachments/assets/2a2d92d5-3bfd-4b57-b038-40a0de29cc16" />
<img width="182" height="97" alt="image" src="https://github.com/user-attachments/assets/742abd7c-94e7-4187-b805-f69c0251d48d" />
<img width="487" height="280" alt="image" src="https://github.com/user-attachments/assets/b66d4d04-9149-47e4-bb27-1b1bbd08b1cb" />
<img width="176" height="101" alt="image" src="https://github.com/user-attachments/assets/47af0aa2-54e3-48df-83cc-c728fb4e36cf" />
<img width="182" height="87" alt="image" src="https://github.com/user-attachments/assets/dfb3fdb2-0c55-4d39-9be3-8ad9157902ec" />
<img width="366" height="267" alt="image" src="https://github.com/user-attachments/assets/731e78e3-42fe-4329-9cbf-09513dc6c13b" />

## User Pages

<img width="1917" height="860" alt="image" src="https://github.com/user-attachments/assets/0c609dfc-e53a-448b-999b-91ac99e8e99e" />
<img width="1905" height="717" alt="image" src="https://github.com/user-attachments/assets/723f9c0c-f514-48dd-919f-859fcf21ba77" />
<img width="1917" height="710" alt="image" src="https://github.com/user-attachments/assets/84eb1575-5400-4a4e-abd6-85d1bea2bfb6" />
<img width="1917" height="756" alt="image" src="https://github.com/user-attachments/assets/c225ffd4-47f1-4245-b6af-45d2f44f1054" />
<img width="1886" height="832" alt="image" src="https://github.com/user-attachments/assets/dbd8582d-fb71-43b8-b162-7461330b66a0" />
<img width="1917" height="871" alt="image" src="https://github.com/user-attachments/assets/f8e55023-dc02-4aff-a847-f6ae2f973dbb" />
<img width="1917" height="420" alt="image" src="https://github.com/user-attachments/assets/26dd448d-9895-4d6d-8fd1-a171f8b04b23" />
<img width="1912" height="832" alt="image" src="https://github.com/user-attachments/assets/21d1634d-f037-4f54-a0b3-4d914e39bc8b" />

The screenshots above illustrate earlier stages of the application interface. The current version also includes the AI and voice accessibility features described in the previous sections.

## How to Run the Application

The project is an ASP.NET Core MVC application designed to run locally on Windows.

### Requirements

- Windows 10 or later
- Visual Studio 2022 with ASP.NET Core development support
- .NET 9 SDK
- Microsoft SQL Server LocalDB
- Python 3.11
- Ollama
- Git
- A modern web browser
- Microphone for speech recognition
- Speakers or headphones for speech synthesis

### ASP.NET Core Application Setup

1. Clone or download this GitHub repository.
2. Open `LibrarieOnline_ECommerce.slnx` in Visual Studio.
3. Restore the required NuGet packages.
4. Configure the SQL Server connection string.
5. Configure the required local administrator settings.
6. Apply the Entity Framework Core migrations.
7. Configure the local AI and speech processing services.
8. Run the application using Visual Studio.
9. Open the local application address displayed by Visual Studio.

Sensitive configuration values should be stored locally and must not be committed to the public repository.

## Local AI Environment

The AI and speech processing services use a separate local working directory:

`%USERPROFILE%\LibrarieOnlineAI`

Expected local directory structure:

```text
LibrarieOnlineAI/
    .venv/
    .venv-tts/
    .venv-stt/
    main.py
    tts_server.py
    stt_server.py
    ro_RO-mihai-medium.onnx
    ro_RO-mihai-medium.onnx.json
```

The Python virtual environments isolate the dependencies required by each subsystem.

### Python AI Environment

Virtual environment:

`.venv`

Main components:

- Python
- FastAPI
- Uvicorn
- Sentence Transformers
- multilingual-e5-small
- BGE Reranker v2-m3

Main service:

`main.py`

Local address:

`http://127.0.0.1:8000`

API documentation:

`http://127.0.0.1:8000/docs`

### Ollama Environment

The conversational AI assistant uses Ollama with the Gemma 3 4B model.

The model must be downloaded locally before use:

```bash
ollama pull gemma3:4b
```

Local address:

`http://127.0.0.1:11434`

### Piper Text-to-Speech Environment

Virtual environment:

`.venv-tts`

Main dependencies:

- piper-tts
- fastapi
- uvicorn
- ONNX Runtime

Main service:

`tts_server.py`

Romanian voice model:

- ro_RO-mihai-medium.onnx
- ro_RO-mihai-medium.onnx.json

Local address:

`http://127.0.0.1:8001`

Health endpoint:

`http://127.0.0.1:8001/health`

### Faster-Whisper Speech-to-Text Environment

Virtual environment:

`.venv-stt`

Main dependencies:

- faster-whisper
- fastapi
- uvicorn
- python-multipart
- CTranslate2

Main service:

`stt_server.py`

Speech recognition model:

- Whisper Small multilingual
- Romanian language recognition
- CPU-based inference
- INT8 computation

Local address:

`http://127.0.0.1:8002`

Health endpoint:

`http://127.0.0.1:8002/health`

The Whisper model must be downloaded and available in the local model cache before offline execution.

## Local Service Startup

The application registers the following hosted services in `Program.cs`:

```csharp
builder.Services.AddHostedService<PythonAIHostedService>();
builder.Services.AddHostedService<OllamaHostedService>();
builder.Services.AddHostedService<PiperTTSHostedService>();
builder.Services.AddHostedService<WhisperSTTHostedService>();
```

These services are responsible for managing the local AI and speech processing processes.

Once the required environments, scripts, dependencies, and models have been configured, the application is designed to start the necessary services automatically.

The Piper and Whisper hosted services also implement Windows Job Object process management to support automatic cleanup of the processes started by the application.

## Offline AI Processing

The application is designed to execute AI and speech processing operations locally.

After the required software, dependencies, and models have been downloaded and configured, the following features can operate without external cloud AI APIs:

- Personalized book recommendations
- Semantic search
- Conversational AI assistance
- Romanian text-to-speech synthesis
- Romanian speech-to-text recognition
- Interactive voice accessibility
- Voice-based delivery address input

An internet connection may be required during initial installation, dependency restoration, and model downloads.

## User Access

### Visitor

- Browse the public book catalog
- View book information
- Register for a User account
- Sign in to an existing account

### Authenticated User

- Browse and search the book catalog
- Manage personal favorites
- Write book reviews
- Rate books
- Receive personalized AI recommendations
- Interact with the virtual assistant
- Use semantic search
- Activate voice accessibility
- Communicate with the virtual assistant using voice
- Manage the shopping cart
- Place orders and preorders
- Use promotional codes
- Dictate delivery addresses
- View order history and notifications
- Manage personal profile information

### Administrator

- Manage books, authors, categories, and publishers
- Manage book covers
- Manage stock and availability
- Manage users and orders
- Configure discounts and promotional offers
- View book popularity and rating statistics
- Access administration functionality

Voice accessibility is available exclusively to authenticated users with the User role.

## Current Limitations

- The application is not currently hosted online.
- Online card payment is simulated; no real payment gateway is integrated.
- AI models and Python virtual environments require separate local configuration.
- Local AI performance depends on the available hardware resources.
- Browser microphone permissions are required for speech recognition.
- Browser autoplay policies may require an initial user interaction before audio playback.
- Speech recognition accuracy may vary depending on pronunciation, microphone quality, and background noise.
- Voice accessibility complements the visual interface but does not represent a formal accessibility certification.
- Automatic Whisper service startup has been implemented and requires final runtime validation.

## Project Status

Academic project under active development.

The project has evolved from a traditional database-driven online bookstore into an intelligent e-commerce platform integrating artificial intelligence, personalized recommendations, semantic search, conversational assistance, and interactive voice accessibility.

The main development objectives are:

- Improving the online book discovery experience
- Providing personalized book recommendations
- Integrating locally executed artificial intelligence
- Improving accessibility through speech synthesis and recognition
- Supporting natural language interaction
- Maintaining a modular and extensible software architecture

Additional improvements, testing, and documentation updates are planned.

## Repository and Architecture Visualization

Source code:

https://github.com/teodorapeanca/LibrarieOnline_E-Commerce

Automatically generated architecture visualization:

https://gitdiagram.com/teodorapeanca/LibrarieOnline_E-Commerce

The automatically generated GitDiagram visualization may simplify or omit certain components.

The architecture diagram included in this README provides an additional overview of the AI, speech processing, application, and database components.

---

Developed as an academic software engineering project using ASP.NET Core MVC, Python, artificial intelligence, and local speech processing technologies.
