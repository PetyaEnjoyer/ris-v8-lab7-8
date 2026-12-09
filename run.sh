#!/bin/bash
# ЛР 7–8 (вариант 8). Запуск в один клик: ./run.sh
# Поднимает API в Docker: http://localhost:5180/swagger
# Учётные записи: ivanov@courses.by / Teacher123! (преподаватель), efimova@study.by / Student123! (студент)
#   ./run.sh        — собрать и запустить
#   ./run.sh stop   — остановить
#   ./run.sh reset  — остановить и удалить базу (при следующем запуске создастся заново)
cd "$(dirname "$0")"

ensure_docker() {
    if ! command -v docker >/dev/null 2>&1; then
        if command -v brew >/dev/null 2>&1; then
            echo "Устанавливаю Docker Desktop через Homebrew..."; brew install --cask docker || exit 1
        else
            echo "Установите Docker Desktop: https://www.docker.com/products/docker-desktop/"; exit 1
        fi
    fi
    if ! docker info >/dev/null 2>&1; then
        echo "Запускаю Docker Desktop..."; open -a Docker
        until docker info >/dev/null 2>&1; do sleep 2; done
    fi
}

case "$1" in
    stop)  ensure_docker; docker compose down; exit ;;
    reset) ensure_docker; docker compose down -v; exit ;;
esac

ensure_docker
# Секрет подписи JWT генерируется один раз и хранится только в локальном файле .env
if [ ! -f .env ]; then
    echo "AUTH_SIGNING_KEY=$(openssl rand -base64 48 | tr -d '\n')" > .env
fi
docker compose up --build -d || exit 1
echo -n "Жду запуска API"
until curl -s http://localhost:5180/api/ping >/dev/null; do echo -n "."; sleep 1; done
echo; echo "Готово: http://localhost:5180/swagger"
open http://localhost:5180/swagger
