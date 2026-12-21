CHAY GAME BANG DOCKER (WEBGL + NGINX)
=====================================

1. Cai va bat Docker Desktop tren Windows (https://www.docker.com/products/docker-desktop/).
2. Neu can build lai WebGL tu Unity:
   - Mo project trong Unity 6000.5.8f1 -> menu Tools -> Build WebGL for Docker
   - Ban build se tu dong xuat ra thu muc DockerWebGL/WebGLBuild/
3. Mo PowerShell tai thu muc DockerWebGL/ va chay:
   docker compose up --build -d
4. Mo trinh duyet vao:
   http://localhost:8080
5. Dung container khi xong:
   docker compose down
