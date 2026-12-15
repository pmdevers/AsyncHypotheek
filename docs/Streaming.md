
## Streaming Aggregates (Left Fold)

Record of events/commands even the once who failed which improves observability.

```mermaid
flowchart LR
    Command@{ shape: h-cyl, label: "Command Topic" }
    State@{ shape: h-cyl, label: "State Topic" }
    Error@{ shape: h-cyl, label: "Error Topic" }
    Frontend --> API
    API{{API}} --> Command
    Command --> Aggregate
    Aggregate{{Aggregate}} --> Validation{IsValid}
    Validation -->|YES| State
    Validation -->|NO| Error
```

## Asynchronous user creation

The client can subscribe to user updates before submitting a request. A `202 Accepted`
response means the command was published, not that the user has been created.

```mermaid
sequenceDiagram
    participant Client
    participant API
    participant Commands as user-events topic
    participant Projector as User projector
    participant State as users topic
    participant Errors as user-errors topic
    participant Consumer as User consumer
    participant Stream as Event channel

    Client->>API: GET /api/users/realtime
    API->>Stream: Subscribe
    Note over Client,API: SSE connection remains open

    Client->>API: POST /api/users/ (user details)
    alt Passwords do not match
        API-->>Client: 400 Bad Request
    else Passwords match
        API->>Commands: Publish CreateUserCommand
        par HTTP response
            API-->>Client: 202 Accepted (user ID)
        and Asynchronous processing
            Commands->>Projector: Consume command
            alt User state is valid
                Projector->>State: Publish user state
                State->>Consumer: Consume user state
                Consumer->>Stream: Publish update
                Stream-->>API: Deliver update
                API-->>Client: SSE users event
            else Projection fails
                Projector->>Errors: Publish error
            end
        end
    end
```

The error topic is not forwarded to the user SSE stream.

# Example of a Command/Event stream

```json
[
    {
        "partitionID": 0,
        "offset": 3,
        "timestamp": 1796743573281,
        "compression": "uncompressed",
        "isTransactional": false,
        "headers": [
            {
                "key": "x-correlation-id",
                "value": {
                    "payload": "\"6ace8575-5525-4768-bde1-dcc4c341c541\"",
                    "encoding": "text"
                }
            },
            {
                "key": "x-event-type",
                "value": {
                    "payload": "\"UserCreated\"",
                    "encoding": "text"
                }
            }
        ],
        "key": {
            "payload": "pmdevers@gmail.com",
            "encoding": "text"
        },
        "value": {
            "payload": {
                "Name": "Patrick Evers"
            },
            "encoding": "json"
        }
    },
    {
        "partitionID": 0,
        "offset": 4,
        "timestamp": 1796743599350,
        "compression": "uncompressed",
        "isTransactional": false,
        "headers": [
            {
                "key": "x-correlation-id",
                "value": {
                    "payload": "\"3b95ebc1-8421-4f27-89ac-4131df1f1d72\"",
                    "encoding": "text"
                }
            },
            {
                "key": "x-event-type",
                "value": {
                    "payload": "\"UserCreated\"",
                    "encoding": "text"
                }
            }
        ],
        "key": {
            "payload": "pmdevers@gmail.com",
            "encoding": "text"
        },
        "value": {
            "payload": {
                "Name": "Patrick Evers"
            },
            "encoding": "json"
        }
    },
    {
        "partitionID": 0,
        "offset": 5,
        "timestamp": 1796743690216,
        "compression": "uncompressed",
        "isTransactional": false,
        "headers": [
            {
                "key": "x-correlation-id",
                "value": {
                    "payload": "\"e92007da-0f49-426a-a9fd-38d4ab4d3131\"",
                    "encoding": "text"
                }
            },
            {
                "key": "x-event-type",
                "value": {
                    "payload": "\"UserNameChanged\"",
                    "encoding": "text"
                }
            }
        ],
        "key": {
            "payload": "pmdevers@gmail.com",
            "encoding": "text"
        },
        "value": {
            "payload": {
                "Name": "Psat"
            },
            "encoding": "json"
        }
    }
]
```

## State stream

```json
[
    {
        "partitionID": 0,
        "offset": 7,
        "timestamp": 1796743579801,
        "compression": "uncompressed",
        "isTransactional": false,
        "headers": [
            {
                "key": "x-correlation-id",
                "value": {
                    "payload": "\"6ace8575-5525-4768-bde1-dcc4c341c541\"",
                    "encoding": "text"
                }
            },
            {
                "key": "x-event-type",
                "value": {
                    "payload": "\"User\"",
                    "encoding": "text"
                }
            }
        ],
        "key": {
            "payload": "pmdevers@gmail.com",
            "encoding": "text"
        },
        "value": {
            "payload": {
                "UserId": "pmdevers@gmail.com",
                "Name": "Patrick Evers",
                "PasswordHash": ""
            },
            "encoding": "json"
        }
    },
    {
        "partitionID": 0,
        "offset": 8,
        "timestamp": 1796743693074,
        "compression": "uncompressed",
        "isTransactional": false,
        "headers": [
            {
                "key": "x-correlation-id",
                "value": {
                    "payload": "\"e92007da-0f49-426a-a9fd-38d4ab4d3131\"",
                    "encoding": "text"
                }
            },
            {
                "key": "x-event-type",
                "value": {
                    "payload": "\"User\"",
                    "encoding": "text"
                }
            }
        ],
        "key": {
            "payload": "pmdevers@gmail.com",
            "encoding": "text"
        },
        "value": {
            "payload": {
                "UserId": "pmdevers@gmail.com",
                "Name": "Psat",
                "PasswordHash": ""
            },
            "encoding": "json"
        }
    }
]
```

## Error Stream

```json
[
    {
        "partitionID": 0,
        "offset": 3,
        "timestamp": 1796743636341,
        "compression": "uncompressed",
        "isTransactional": false,
        "headers": [
            {
                "key": "x-correlation-id",
                "value": {
                    "payload": "\"3b95ebc1-8421-4f27-89ac-4131df1f1d72\"",
                    "encoding": "text"
                }
            },
            {
                "key": "x-event-type",
                "value": {
                    "payload": "\"AggregateError\"",
                    "encoding": "text"
                }
            }
        ],
        "key": {
            "payload": "pmdevers@gmail.com",
            "encoding": "text"
        },
        "value": {
            "payload": {
                "Key": "pmdevers@gmail.com",
                "EventName": "UserCreated",
                "ErrorMessage": "User already exists.",
                "Offset": 4,
                "Timestamp": "2026-12-08T15:27:16.3407746Z"
            },
            "encoding": "json"
        }
    }
]
```

